using commonItems.Serialization;
using System;
using System.Buffers;
using System.Text;

namespace commonItems;

public sealed class StringOfItem : IPDXSerializable {
	public StringOfItem(string itemString) {
		str = itemString;
	}
	public StringOfItem(BufferedReader reader) {
		var next = Parser.GetNextLexeme(reader);
		var sb = new StringBuilder();
		if (next is "=" or "?=") {
			next = Parser.GetNextLexeme(reader);
		}
		if (next is "rgb" or "hsv" or "HSV" or "hsv360") { // A color: "color = hsv360 { 40 50 70 }" is one item, braces and all.
			// Melted saves put the brace on a line of its own: "color=rgb\n\t\t\t{ 2 4 8 }".
			int peeked;
			while ((peeked = reader.Peek()) != -1 && char.IsWhiteSpace((char)peeked)) {
				reader.Read();
			}
			if ((char)reader.Peek() == '{') { // but not "type = rgb"
				sb.Append(next).Append(' ');
				next = Parser.GetNextLexeme(reader);
			}
		}
		sb.Append(next);

		if (next == "{") {
			AppendBracedContent(reader, sb);
		}
		str = sb.ToString();
	}

	private static readonly SearchValues<char> BracedContentStops = SearchValues.Create("\"\\{}");

	private static void AppendBracedContent(BufferedReader reader, StringBuilder sb) {
		var state = new BracedContentState();
		while (!reader.EndOfStream) {
			// Copy straight from the reader's buffer up to the next character that matters here.
			if (TryCopyPlainRun(reader, sb)) {
				state.OnCopiedPlainRun();
				continue;
			}

			char inputChar = (char)reader.Read();
			sb.Append(inputChar);
			if (state.Observe(inputChar)) {
				return;
			}
		}
	}

	/// <summary>
	/// Copies the buffered run of characters that cannot affect quoting or brace depth.
	/// Returns false when the next character has to be inspected one by one.
	/// </summary>
	private static bool TryCopyPlainRun(BufferedReader reader, StringBuilder sb) {
		var buffered = reader.GetBufferedChars();
		if (buffered.IsEmpty) {
			return false;
		}

		var stopIndex = buffered.IndexOfAny(BracedContentStops);
		var runLength = stopIndex < 0 ? buffered.Length : stopIndex;
		if (runLength == 0) {
			return false;
		}

		sb.Append(buffered[..runLength]);
		reader.Consume(runLength);
		return true;
	}

	/// <summary>Tracks quoting and nesting while the content of a braced item is copied.</summary>
	private struct BracedContentState {
		private bool inQuotes;
		private int braceDepth = 1;
		private int backslashRun; // consecutive backslashes immediately before the current character

		public BracedContentState() { }

		/// <summary>
		/// Plain runs never end with a backslash, so they break any run of backslashes.
		/// </summary>
		public void OnCopiedPlainRun() {
			backslashRun = 0;
		}

		/// <summary>
		/// Records one character, returning true once the closing brace of the item is consumed.
		/// </summary>
		public bool Observe(char inputChar) {
			if (inputChar == '\\') {
				++backslashRun;
				return false;
			}

			bool isEscaped = backslashRun % 2 == 1; // odd number of backslashes means the character is escaped
			backslashRun = 0;

			if (inputChar == '"') {
				if (!isEscaped) {
					inQuotes = !inQuotes;
				}
				return false;
			}
			if (inQuotes) {
				return false;
			}
			if (inputChar == '{') {
				++braceDepth;
				return false;
			}
			if (inputChar != '}') {
				return false;
			}

			--braceDepth;
			return braceDepth == 0;
		}
	}

	public bool IsArrayOrObject() {
		var indexOfBracket = str.IndexOf('{');
		return indexOfBracket != -1 && (!str.Contains('"') || str.IndexOf('"') > indexOfBracket);
	}

	public string Serialize(string indent, bool withBraces) => ToString();
	public override string ToString() => str;

	private readonly string str;
}