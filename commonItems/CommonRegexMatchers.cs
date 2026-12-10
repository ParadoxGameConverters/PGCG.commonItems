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

	// ^-?\d+(.\d+)?$  ('.' is any character but \n)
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
		return input[firstNonDigit] != '\n' && fraction.Length > 0 && AllDigits(fraction);
	}

	// ^"-?\d+(.\d+)?"$
	public static bool IsQuotedFloat(ReadOnlySpan<char> input) {
		return input.Length > 2 && input[0] == '"' && input[^1] == '"' && IsFloat(input[1..^1]);
	}

	// ^(?!@).*[^\s=\{\}\[\]\"]+$
	public static bool IsString(ReadOnlySpan<char> input) {
		return input.Length > 0 && input[0] != '@' && !input.Contains('\n') && !IsStringDelimiter(input[^1]);
	}

	// ^"[^\n\"]+"$
	public static bool IsQuotedString(ReadOnlySpan<char> input) {
		return input.Length > 2 && input[0] == '"' && input[^1] == '"' && input[1..^1].IndexOfAny('\n', '"') < 0;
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
		if (input.Length == 0) {
			return false;
		}

		var position = 0;
		while (position < input.Length && char.IsDigit(input[position])) {
			++position;
		}
		if (position == 0) {
			return false;
		}
		if (position == input.Length) {
			return true;
		}

		if (input[position] == '.') {
			if (position == input.Length - 1) {
				return true;
			}

			++position;
			var segmentStart = position;
			while (position < input.Length && char.IsDigit(input[position])) {
				++position;
			}
			if (position == segmentStart) {
				return false;
			}
			if (position == input.Length) {
				return true;
			}

			if (input[position] == '.') {
				if (position == input.Length - 1) {
					return true;
				}

				++position;
				segmentStart = position;
				while (position < input.Length && char.IsDigit(input[position])) {
					++position;
				}
				if (position == segmentStart) {
					return false;
				}
				if (position == input.Length) {
					return true;
				}

				return input[position] == '.' && position == input.Length - 1;
			}
			return false;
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