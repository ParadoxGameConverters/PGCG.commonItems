using System;
using System.Buffers;

namespace commonItems;

public static class ParserHelpers {
	public static void IgnoreItem(BufferedReader reader) {
		var next = Parser.GetNextLexeme(reader);
		if (next is "=" or "?=") {
			next = Parser.GetNextLexeme(reader);
		}
		if (next is "rgb" or "hsv" or "HSV" or "hsv360") { // Needed for ignoring color. Example: "color = rgb { 2 4 8 }"
			// Melted saves put the brace on a line of its own: "color2=rgb\n\t\t\t{ 2 4 8 }".
			int peeked;
			while ((peeked = reader.Peek()) != -1 && char.IsWhiteSpace((char)peeked)) {
				reader.Read();
			}
			if ((char)reader.Peek() == '{') {
				next = Parser.GetNextLexeme(reader);
			} else { // don't go further in cases like "type = rgb"
				return;
			}
		}
		if (next == "{") {
			SkipBracedItem(reader);
		}
	}

	private static void SkipBracedItem(BufferedReader reader) {
		int braceDepth = 1;
		char previousChar = '\0';
		int tokenLength = 0;
		int backslashRun = 0; // consecutive backslashes immediately before the current character
		var state = State.Normal;

		while (!reader.EndOfStream) {
			// Skip straight through the reader's buffer up to the next character that can change the state, depth or token start.
			var buffered = reader.GetBufferedChars();
			if (!buffered.IsEmpty) {
				var runLength = state switch {
					State.InQuotes or State.InLiteralQuote => buffered.IndexOf('"'),
					State.InInterpolatedExpression => buffered.IndexOf(']'),
					_ => buffered.IndexOfAny(NormalStateStops),
				};
				if (runLength < 0) {
					runLength = buffered.Length;
				}
				if (runLength > 0) {
					var run = buffered[..runLength];
					if (state == State.Normal) {
						tokenLength = TokenLengthAfter(run, tokenLength);
					} else if (state == State.InQuotes) {
						backslashRun = BackslashRunAfter(run, backslashRun);
					}
					previousChar = run[^1];
					reader.Consume(runLength);
					continue;
				}
			}

			var currentChar = (char)reader.Read();
			switch (state) {
				case State.InQuotes:
					state = HandleInQuotes(currentChar, ref previousChar, ref tokenLength, ref backslashRun);
					break;
				case State.InLiteralQuote:
					state = HandleInLiteralQuote(currentChar, ref previousChar, ref tokenLength);
					break;
				case State.InInterpolatedExpression:
					state = HandleInInterpolatedExpression(currentChar, ref previousChar, ref tokenLength);
					break;
				default:
					state = HandleDefaultChar(currentChar, reader, ref previousChar, ref tokenLength, ref braceDepth);
					break;
			}
			if (state == State.Exited) return;
		}
	}

	// In the normal state, these characters are handled one by one; the others only update tokenLength and previousChar.
	private static readonly SearchValues<char> NormalStateStops = SearchValues.Create("#\"[{}");

	// The tokenLength that HandleDefaultChar arrives at after the run, none of whose characters is in NormalStateStops.
	private static int TokenLengthAfter(ReadOnlySpan<char> run, int tokenLength) {
		for (var i = run.Length - 1; i >= 0; --i) {
			var c = run[i];
			if (c is '=' or '?' || char.IsWhiteSpace(c)) {
				return run.Length - 1 - i;
			}
		}
		return tokenLength + run.Length;
	}

	// The backslash run that is still open at the end of the run, carried over from the characters before it.
	private static int BackslashRunAfter(ReadOnlySpan<char> run, int backslashRun) {
		var trailingBackslashes = 0;
		for (var i = run.Length - 1; i >= 0 && run[i] == '\\'; --i) {
			++trailingBackslashes;
		}
		return trailingBackslashes == run.Length ? backslashRun + run.Length : trailingBackslashes;
	}

	private static State HandleInQuotes(char currentChar, ref char previousChar, ref int tokenLength, ref int backslashRun) {
		if (currentChar == '\\') {
			++backslashRun;
			previousChar = currentChar;
			return State.InQuotes;
		}
		// Only an odd number of backslashes escapes the quote.
		var closesString = currentChar == '"' && backslashRun % 2 == 0;
		backslashRun = 0;
		previousChar = currentChar;
		if (closesString) {
			// The closing quote ends the token, so the next character starts a new one: "a""{" is two quoted strings.
			tokenLength = 0;
			return State.Normal;
		}
		return State.InQuotes;
	}

	private static State HandleInLiteralQuote(char currentChar, ref char previousChar, ref int tokenLength) {
		if (currentChar == '"' && previousChar == ')') {
			// The closing quote ends the token, so the next character starts a new one.
			tokenLength = 0;
			previousChar = currentChar;
			return State.Normal;
		}
		previousChar = currentChar;
		return State.InLiteralQuote;
	}

	private static State HandleInInterpolatedExpression(char currentChar, ref char previousChar, ref int tokenLength) {
		if (currentChar == ']') {
			// The closing bracket ends the token, so the next character starts a new one.
			tokenLength = 0;
			previousChar = currentChar;
			return State.Normal;
		}
		previousChar = currentChar;
		return State.InInterpolatedExpression;
	}

	private static State HandleDefaultChar(char currentChar, BufferedReader reader, ref char previousChar, ref int tokenLength, ref int braceDepth) {
		if (currentChar == '#') {
			reader.SkipRestOfLine();
			previousChar = '\n';
			tokenLength = 0;
			return State.Normal;
		}

		if (currentChar == '"') {
			if (tokenLength == 0) {
				previousChar = currentChar;
				return State.InQuotes;
			}
			if (tokenLength == 1 && previousChar == 'R') {
				previousChar = currentChar;
				return State.InLiteralQuote;
			}
			++tokenLength;
			previousChar = currentChar;
			return State.Normal;
		}

		if (currentChar == '[' && previousChar == '@') {
			previousChar = currentChar;
			return State.InInterpolatedExpression;
		}

		if (char.IsWhiteSpace(currentChar)) {
			tokenLength = 0;
			previousChar = currentChar;
			return State.Normal;
		}

		if (currentChar == '{') {
			++braceDepth;
			tokenLength = 0;
			previousChar = currentChar;
			return State.Normal;
		}

		if (currentChar == '}') {
			--braceDepth;
			if (braceDepth == 0) return State.Exited;
			tokenLength = 0;
			previousChar = currentChar;
			return State.Normal;
		}

		if (currentChar is '=' or '?') {
			tokenLength = 0;
			previousChar = currentChar;
			return State.Normal;
		}

		++tokenLength;
		previousChar = currentChar;
		return State.Normal;
	}

	private enum State {
		Normal,
		InQuotes,
		InLiteralQuote,
		InInterpolatedExpression,
		Exited
	}

	public static void IgnoreAndLogItem(BufferedReader sr, string keyword) {
		IgnoreItem(sr);
		Logger.Debug($"Ignoring keyword: {keyword}");
	}
}