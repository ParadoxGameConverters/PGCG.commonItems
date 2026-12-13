using System;
using System.Buffers;
using System.Text.RegularExpressions;

namespace commonItems;

/// <summary>
/// Hand-written equivalents of the CommonRegexes patterns, as used by the parser:
/// each one says whether the regex's first match covers the whole input.
/// They agree with the regexes on every input, \n and non-ASCII characters included.
/// </summary>
public static class CommonRegexMatchers {
	private static readonly SearchValues<char> CatchallExcluded = SearchValues.Create("?={}");

	/// <summary>Returns the matcher for one of the CommonRegexes instances, or null for any other regex.</summary>
	internal static Matcher? For(Regex regex) {
		if (ReferenceEquals(regex, CommonRegexes.Catchall)) {
			return IsCatchall;
		}
		if (ReferenceEquals(regex, CommonRegexes.Integer)) {
			return IsInteger;
		}
		if (ReferenceEquals(regex, CommonRegexes.QuotedInteger)) {
			return IsQuotedInteger;
		}
		if (ReferenceEquals(regex, CommonRegexes.Float)) {
			return IsFloat;
		}
		if (ReferenceEquals(regex, CommonRegexes.QuotedFloat)) {
			return IsQuotedFloat;
		}
		if (ReferenceEquals(regex, CommonRegexes.String)) {
			return IsString;
		}
		if (ReferenceEquals(regex, CommonRegexes.QuotedString)) {
			return IsQuotedString;
		}
		if (ReferenceEquals(regex, CommonRegexes.Variable)) {
			return IsVariable;
		}
		if (ReferenceEquals(regex, CommonRegexes.Date)) {
			return IsDate;
		}
		if (ReferenceEquals(regex, CommonRegexes.InterpolatedExpression)) {
			return IsInterpolatedExpression;
		}
		return null;
	}

	// ^".+"|[^?={}]+$
	// The first alternative is tried first and wins even when it is shorter than the input: it runs from the opening
	// quote to the last quote before the first \n.
	public static bool IsCatchall(ReadOnlySpan<char> input) {
		if (input.Length > 1 && input[0] == '"') {
			var firstLine = input;
			var newLine = input.IndexOf('\n');
			if (newLine >= 0) {
				firstLine = input[..newLine];
			}
			var lastQuote = firstLine.LastIndexOf('"');
			if (lastQuote >= 2) {
				return lastQuote == input.Length - 1;
			}
		}
		return input.Length > 0 && !input.ContainsAny(CatchallExcluded);
	}

	// ^-?\d+$
	public static bool IsInteger(ReadOnlySpan<char> input) {
		if (input.Length > 0 && input[0] == '-') {
			input = input[1..];
		}
		return input.Length > 0 && AllDigits(input);
	}

	// ^"-?\d+"$
	public static bool IsQuotedInteger(ReadOnlySpan<char> input) {
		return input.Length > 2 && input[0] == '"' && input[^1] == '"' && IsInteger(input[1..^1]);
	}

	// ^-?\d+(\.\d+)?$
	public static bool IsFloat(ReadOnlySpan<char> input) {
		if (input.Length > 0 && input[0] == '-') {
			input = input[1..];
		}
		var firstNonDigit = 0;
		while (firstNonDigit < input.Length && char.IsDigit(input[firstNonDigit])) {
			++firstNonDigit;
		}
		if (firstNonDigit == 0) {
			return false;
		}
		if (firstNonDigit == input.Length) {
			return true;
		}
		var fraction = input[(firstNonDigit + 1)..];
		return input[firstNonDigit] == '.' && fraction.Length > 0 && AllDigits(fraction);
	}

	// ^"-?\d+(\.\d+)?"$
	public static bool IsQuotedFloat(ReadOnlySpan<char> input) {
		return input.Length > 2 && input[0] == '"' && input[^1] == '"' && IsFloat(input[1..^1]);
	}

	// ^(?!@)[^\s={}\[\]"]+$
	public static bool IsString(ReadOnlySpan<char> input) {
		if (input.IsEmpty || input[0] == '@') {
			return false;
		}
		foreach (var c in input) {
			if (IsStringDelimiter(c)) {
				return false;
			}
		}
		return true;
	}

	// ^"(?:[^"\\\n]|\\[^\n])+"$
	public static bool IsQuotedString(ReadOnlySpan<char> input) {
		if (input.Length < 3 || input[0] != '"' || input[^1] != '"') {
			return false;
		}
		var inner = input[1..^1];
		for (var i = 0; i < inner.Length; ++i) {
			var c = inner[i];
			if (c == '\n') {
				return false;
			}
			if (c == '\\') {
				// A backslash escapes the next character, so a quote after an odd run of
				// backslashes doesn't close the string.
				if (i + 1 >= inner.Length || inner[i + 1] == '\n') {
					return false;
				}
				++i;
			} else if (c == '"') {
				return false;
			}
		}
		return true;
	}

	// ^@[^\s=\{\}\[\]\"]+$
	public static bool IsVariable(ReadOnlySpan<char> input) {
		if (input.Length < 2 || input[0] != '@') {
			return false;
		}
		foreach (var c in input[1..]) {
			if (IsStringDelimiter(c)) {
				return false;
			}
		}
		return true;
	}

	// ^-?\d+([.]\d+)?([.]\d+)?\.?$
	public static bool IsDate(ReadOnlySpan<char> input) {
		if (input.Length > 0 && input[0] == '-') {
			input = input[1..];
		}
		// Up to three digit segments, each one followed by a '.' that may also end the date.
		for (var segment = 0; segment < 3; ++segment) {
			var digitCount = CountLeadingDigits(input);
			if (digitCount == 0) {
				return false;
			}
			input = input[digitCount..];
			if (input.IsEmpty) {
				return true;
			}
			if (input[0] != '.') {
				return false;
			}
			input = input[1..];
			if (input.IsEmpty) {
				return true;
			}
		}
		return false;
	}

	// ^@([\s\S]+)|(\[[\s\S]*\])$
	public static bool IsInterpolatedExpression(ReadOnlySpan<char> input) {
		if (input.Length > 1 && input[0] == '@') {
			return true;
		}
		return input.Length >= 2 && input[0] == '[' && input[^1] == ']';
	}

	private static int CountLeadingDigits(ReadOnlySpan<char> input) {
		var count = 0;
		while (count < input.Length && char.IsDigit(input[count])) {
			++count;
		}
		return count;
	}

	private static bool AllDigits(ReadOnlySpan<char> input) {
		foreach (var c in input) {
			if (!char.IsDigit(c)) {
				return false;
			}
		}
		return true;
	}

	private static bool IsStringDelimiter(char c) {
		return c is '=' or '{' or '}' or '[' or ']' or '"' || char.IsWhiteSpace(c);
	}
}