using System;
using System.Collections.Generic;

namespace commonItems.Linguistics;

public static partial class StringExtensions {
	public static string TrimNonAlphanumericEnding(this string str) {
		if (string.IsNullOrEmpty(str)) return str;
		int end = str.Length - 1;
		while (end >= 0 && !char.IsLetterOrDigit(str[end])) {
			end--;
		}
		return end < 0 ? string.Empty : str[..(end + 1)];
	}

	// Function for trimming non-letter characters from the end.
	public static string TrimNonLetterEnding(this string str) {
		if (string.IsNullOrEmpty(str)) return str;
		int end = str.Length - 1;
		while (end >= 0 && !char.IsLetter(str[end])) {
			end--;
		}
		return end < 0 ? string.Empty : str[..(end + 1)];
	}

	private static string ApplyAdjectiveRules(this string str, OrderedDictionary<string, string> rules, bool multipleIterations = false) {
		foreach (var (ending, adjectiveEnding) in rules) {
			if (!TryApplyAdjectiveRule(str, ending, adjectiveEnding, out var adjective)) {
				continue;
			}
			if (multipleIterations && adjective != str) {
				return adjective.ApplyAdjectiveRules(rules, multipleIterations);
			}
			return adjective;
		}
		return ApplyAdjectiveFallback(str, rules, multipleIterations);
	}

	private static bool TryApplyAdjectiveRule(string str, string ending, string adjectiveEnding, out string adjective) {
		const string consonantPlaceholder = "[c]";
		const string vowelPlaceholder = "[v]";
		adjective = string.Empty;

		var evaluatedStr = str;
		var evaluatedEnding = ending;

		string consonant = string.Empty;
		string vowel = string.Empty;

		var asteriskOrClosingBracketPos = ending.LastIndexOfAny(['*', ']']);
		string literalEnding = ending[(asteriskOrClosingBracketPos + 1)..];
		if (!str.EndsWith(literalEnding, StringComparison.Ordinal)) {
			return false;
		}

		// Patterns may also carry a literal prefix before the '*', e.g. "Mare *".
		var asteriskPos = ending.IndexOf('*');
		string literalPrefix = asteriskPos > 0 ? ending[..asteriskPos] : string.Empty;
		if (literalPrefix.Length > 0 && !str.StartsWith(literalPrefix, StringComparison.Ordinal)) {
			return false;
		}

		evaluatedEnding = evaluatedEnding[..evaluatedEnding.LastIndexOf(literalEnding, StringComparison.Ordinal)];
		evaluatedStr = evaluatedStr[..evaluatedStr.LastIndexOf(literalEnding, StringComparison.Ordinal)];

		if (evaluatedEnding.EndsWith(consonantPlaceholder)) {
			char previousChar = evaluatedStr[^1];
			if (!previousChar.IsConsonant()) {
				return false;
			}

			consonant = previousChar.ToString();
			evaluatedStr = evaluatedStr[..^1];
		} else if (evaluatedEnding.EndsWith(vowelPlaceholder)) {
			char previousChar = evaluatedStr[^1];
			if (!previousChar.IsVowel()) {
				return false;
			}

			vowel = previousChar.ToString();
			evaluatedStr = evaluatedStr[..^1];
		}

		if (evaluatedStr.Length < literalPrefix.Length) {
			return false;
		}
		string commonPart = evaluatedStr[literalPrefix.Length..];

		adjective = adjectiveEnding
			.Replace("*", commonPart)
			.Replace("[c]", consonant)
			.Replace("[v]", vowel);
		return true;
	}

	private static string ApplyAdjectiveFallback(string str, OrderedDictionary<string, string> rules, bool multipleIterations) {
		if (multipleIterations) {
			return str;
		}

		var foldedStr = str.FoldToASCII();
		if (foldedStr != str) {
			return foldedStr.ApplyAdjectiveRules(rules, multipleIterations);
		}

		var trimmedStr = str.TrimNonLetterEnding();
		if (trimmedStr != str) {
			return trimmedStr.ApplyAdjectiveRules(rules, multipleIterations);
		}

		// fallback
		Logger.Warn($"No matching adjective rule found for \"{str}\"!");
		return $"{str}ite";
	}

	public static string GetAdjective(this string str) => str
		.ApplyAdjectiveRules(AdjectiveRewriteRules, multipleIterations: true)
		.ApplyAdjectiveRules(AdjectiveRules, multipleIterations: false);
}