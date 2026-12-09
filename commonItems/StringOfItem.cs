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
		bool inQuotes = false;
		int braceDepth = 1;
		int backslashRun = 0; // consecutive backslashes immediately before the current character
		while (!reader.EndOfStream) {
			// Copy straight from the reader's buffer up to the next character that matters here.
			var buffered = reader.GetBufferedChars();
			if (!buffered.IsEmpty) {
				var runLength = buffered.IndexOfAny(BracedContentStops);
				if (runLength < 0) {
					runLength = buffered.Length;
				}
				if (runLength > 0) {
					sb.Append(buffered[..runLength]);
					backslashRun = 0;
					reader.Consume(runLength);
					continue;
				}
			}

			char inputChar = (char)reader.Read();
			sb.Append(inputChar);

			if (inputChar == '"') {
				if (backslashRun % 2 == 0) { // even number of backslashes means quote is not escaped
					inQuotes = !inQuotes;
				}
				backslashRun = 0;
			} else if (inputChar == '\\') {
				++backslashRun;
			} else {
				backslashRun = 0;
			}
			if (inputChar == '{' && !inQuotes) {
				++braceDepth;
			} else if (inputChar == '}' && !inQuotes) {
				--braceDepth;
				if (braceDepth == 0) {
					return;
				}
			}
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