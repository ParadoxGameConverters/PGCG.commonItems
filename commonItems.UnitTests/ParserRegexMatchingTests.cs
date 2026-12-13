using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Xunit;

namespace commonItems.UnitTests;

// The parser matches the CommonRegexes instances with hand-written functions instead of running the regexes.
// A copy of the same pattern made with new Regex is a different instance, so it still goes through the regex engine:
// both must accept exactly the same tokens.
public sealed class ParserRegexMatchingTests {
	public static TheoryData<string, string> Cases() {
		var regexes = new[] {
			nameof(CommonRegexes.Catchall), nameof(CommonRegexes.Integer), nameof(CommonRegexes.QuotedInteger), nameof(CommonRegexes.Float),
			nameof(CommonRegexes.QuotedFloat), nameof(CommonRegexes.String), nameof(CommonRegexes.QuotedString), nameof(CommonRegexes.Variable),
			nameof(CommonRegexes.Date), nameof(CommonRegexes.InterpolatedExpression),
		};
		var inputs = new[] {
			"key", "1", "-1", "-", "--1", "1-", "123456", "1.5", "-1.5", "1x5", "1.", ".5", "1..5", "1.5.5", "1444.11.11", "1:5",
			"1918.11.", "-1918.11.", "1918.11.11.", "1.5.5.", "1444.11.11.11","1918a.11.11", "1918.11a.11", "1918.11.11a",
			"-.", "-1.", "\u0661\u0662.\u0663\u0664", "\u0661\u0662.\u0663\u0664.\u0665",
			"\u0661\u0662", "1\u0663", "\u00BD", "\"1\"", "\"-1\"", "\"1.5\"", "\"1x5\"", "\"\"", "\"a\"", "\"a b\"", "\"a\"b", "\"a\"b\"",
			"\"a\\\"b\"", "\"multi\nline\"", "\"a\u00A0b\"", "a\"", "@var", "@", "@[a+b]", "a@b", "R\"(raw)\"", "R\"(a \"b\")\"",
			"x?y", "\"?\"", "\"{\"", "\"=\"", "[a]", "[]", "[@]", "@[]", "@@", "@[", "a]", "x[a]", "[a]x", "\u010Cevap\u010Di\u0107i", "a\u2028", "\"\u2028\"",
			// Lexemes from the C++ tests added in commonItems#380.
			"0", "123", "-123", "12.5", "\"42\"", "\"-42\"", "\"4 2\"", "x1", "1.25", "-1.25", "12x34", "1:2", "\"12x34\"", "\"-\"", "abc",
			"word", "with_underscore", "a^b", "a?b", "a[b", "a]b", "\"quoted\"", "\"two words\"", "\"quoted { = } text\"", "\"x\"", "a b", "\u00E9t\u00E9",
			// Quoted strings with escaped quotes, as produced by the lexer.
			"\"a\\\\\"", "\"a\\\"", "\"C:\\path\"", "\"C:\\path\\\"", "\"More \\\"This is you\\\" Flavor\"",
		};
		var data = new TheoryData<string, string>();
		foreach (var regex in regexes) {
			foreach (var input in inputs) {
				data.Add(regex, input);
			}
		}
		return data;
	}

	[Theory]
	[MemberData(nameof(Cases))]
	public void CommonRegexesMatchTheSameTokensAsTheRegexEngine(string regexName, string input) {
		var commonRegex = (Regex)typeof(CommonRegexes).GetProperty(regexName)!.GetValue(null)!;
		var copy = new Regex(commonRegex.ToString());

		Assert.Equal(MatchedTokens(copy, input), MatchedTokens(commonRegex, input));
	}

	private static List<string> MatchedTokens(Regex regex, string input) {
		var matched = new List<string>();
		var parser = new Parser();
		parser.RegisterRegex(regex, (_, token) => matched.Add(token));
		parser.ParseStream(new BufferedReader(input));
		return matched;
	}

	[Fact]
	public void QuotedTokenIsRetriedWithoutQuotesAgainstKeywordsAndRegexes() {
		var keywords = new List<string>();
		var integers = new List<string>();
		var parser = new Parser();
		parser.RegisterKeyword("key", (_, token) => keywords.Add(token));
		parser.RegisterRegex(CommonRegexes.Integer, (_, token) => integers.Add(token));

		parser.ParseStream(new BufferedReader("\"key\" \"12\" \"k\""));

		Assert.Equal(["\"key\""], keywords);
		Assert.Equal(["\"12\""], integers);
	}

	[Fact]
	public void OnlyTheFirstMatchOfAnOrdinaryRegexCounts() {
		// In "ab", the first match of a|ab is "a", which is shorter than the token, so the token is not matched, as with Regex.Match.
		var matched = new List<string>();
		var parser = new Parser();
		parser.RegisterRegex("a|ab", (_, token) => matched.Add(token));

		parser.ParseStream(new BufferedReader("a ab b"));

		Assert.Equal(["a"], matched);
	}

	[Fact]
	public void AllRegexRegistrationOverloadsInvokeTheirCallbacks() {
		var callbacks = new List<string>();

		var patternWithToken = new Parser();
		patternWithToken.RegisterRegex("^pattern$", (_, token) => callbacks.Add($"pattern:{token}"));
		patternWithToken.ParseStream(new BufferedReader("pattern"));

		var patternWithoutToken = new Parser();
		patternWithoutToken.RegisterRegex("^pattern$", _ => callbacks.Add("pattern"));
		patternWithoutToken.ParseStream(new BufferedReader("pattern"));

		var regexWithToken = new Parser();
		regexWithToken.RegisterRegex(CommonRegexes.Integer, (_, token) => callbacks.Add($"integer:{token}"));
		regexWithToken.ParseStream(new BufferedReader("12"));

		var regexWithoutToken = new Parser();
		regexWithoutToken.RegisterRegex(CommonRegexes.Integer, _ => callbacks.Add("integer"));
		regexWithoutToken.ParseStream(new BufferedReader("12"));

		Assert.Equal(["pattern:pattern", "pattern", "integer:12", "integer"], callbacks);
	}

	[Fact]
	public void MatcherRegistrationSupportsBothCallbackOverloadsAndQuotedRetry() {
		var withToken = new List<string>();
		var withoutToken = new List<string>();
		var dates = new List<string>();
		var expressions = new List<string>();
		var parser = new Parser();
		parser.RegisterMatcher(CommonRegexMatchers.IsInteger, (_, token) => withToken.Add(token));
		parser.RegisterKeyword("plain", _ => withoutToken.Add("plain"));
		parser.RegisterMatcher(
			static input => input.SequenceEqual("custom".AsSpan()),
			_ => withoutToken.Add("custom"));
		parser.RegisterMatcher(CommonRegexMatchers.IsDate, (_, token) => dates.Add(token));
		parser.RegisterMatcher(CommonRegexMatchers.IsInterpolatedExpression, (_, token) => expressions.Add(token));

		parser.ParseStream(new BufferedReader("\"12\" \"plain\" \"custom\" 1918.11.11 @[a+b]"));

		Assert.Equal(["\"12\""], withToken);
		Assert.Equal(["plain", "custom"], withoutToken);
		Assert.Equal(["1918.11.11"], dates);
		Assert.Equal(["@[a+b]"], expressions);
	}

	[Fact]
	public void CatchallMatcherPreservesFirstAlternativePrecedenceAcrossNewline() {
		const string input = "\"value\"\n";

		var regexMatch = CommonRegexes.Catchall.Match(input);

		Assert.False(regexMatch.Success && regexMatch.Length == input.Length);
		Assert.False(CommonRegexMatchers.IsCatchall(input));
	}

	[Theory]
	[InlineData("1918", true)]
	[InlineData("-1918", true)]
	[InlineData("1918.11", true)]
	[InlineData("-1918.11.", true)]
	[InlineData("1918.11.11.", true)]
	[InlineData("1918.11.11.11", false)]
	[InlineData("1918..11", false)]
	[InlineData("1918.11..", false)]
	[InlineData("1918x", false)]
	[InlineData(".", false)]
	[InlineData("-", false)]
	[InlineData("", false)]
	[InlineData("\u0661\u0662.\u0663", true)]
	public void DateMatcherMatchesRegexEngineExactly(string input, bool expected) {
		Assert.Equal(expected, CommonRegexes.Date.Match(input).Success);
		Assert.Equal(expected, CommonRegexMatchers.IsDate(input));
	}

	[Theory]
	[InlineData("@", false)]
	[InlineData("@var", true)]
	[InlineData("@[a+b]", true)]
	[InlineData("[]", true)]
	[InlineData("[a]", true)]
	[InlineData("x[a]", false)]
	[InlineData("[a]x", false)]
	[InlineData("[a][b]", true)]
	[InlineData("x[a][b]", false)]
	public void InterpolatedExpressionMatcherMatchesRegexEngineExactly(string input, bool expected) {
		Assert.Equal(expected, CommonRegexes.InterpolatedExpression.Match(input).Success && CommonRegexes.InterpolatedExpression.Match(input).Length == input.Length);
		Assert.Equal(expected, CommonRegexMatchers.IsInterpolatedExpression(input));
	}

	[Theory]
	[InlineData("\"a\"", true)]
	[InlineData("\"a b\"", true)]
	[InlineData("\"a\\\\\"", true)]
	[InlineData("\"C:\\path\"", true)]
	[InlineData("\"a\\\"b\"", true)]
	[InlineData("\"More \\\"This is you\\\" Flavor\"", true)]
	[InlineData("\"a\"b\"", false)]
	[InlineData("\"\"", false)]
	[InlineData("\"a\\\"", false)]
	[InlineData("\"C:\\path\\\"", false)]
	[InlineData("\"multi\nline\"", false)]
	public void QuotedStringMatcherMatchesRegexEngineExactly(string input, bool expected) {
		var match = CommonRegexes.QuotedString.Match(input);
		Assert.Equal(expected, match.Success && match.Length == input.Length);
		Assert.Equal(expected, CommonRegexMatchers.IsQuotedString(input));
	}

	[Fact]
	public void RegexRulesImplementValueEquality() {
		var ruleType = typeof(Parser).Assembly.GetType("commonItems.Rule", throwOnError: true)!;
		var constructor = ruleType.GetConstructor(
			BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
			binder: null,
			[typeof(object), typeof(Delegate)],
			modifiers: null)!;
		Matcher matcher = CommonRegexMatchers.IsInteger;
		Matcher differentMatcher = CommonRegexMatchers.IsFloat;
		SimpleDel callback = static _ => { };
		SimpleDel differentCallback = static _ => { };
		var rule = constructor.Invoke([matcher, callback]);
		var equalRule = constructor.Invoke([matcher, callback]);
		var differentMatcherRule = constructor.Invoke([differentMatcher, callback]);
		var differentCallbackRule = constructor.Invoke([matcher, differentCallback]);
		var equals = ruleType.GetMethod(nameof(object.Equals), [ruleType])!;
		var equatable = typeof(IEquatable<>).MakeGenericType(ruleType);

		Assert.True(equatable.IsAssignableFrom(ruleType));
		Assert.True((bool)equals.Invoke(rule, [equalRule])!);
		Assert.False((bool)equals.Invoke(rule, [differentMatcherRule])!);
		Assert.False((bool)equals.Invoke(rule, [differentCallbackRule])!);
	}
}