using System.Text.RegularExpressions;
using Xunit;

namespace commonItems.UnitTests;

public sealed class CommonRegexesTests {
	private sealed class TestParser(bool implicitVariableHandling = true) : Parser(implicitVariableHandling);

	[Fact]
	public void VariableRegexMatchesVariables() {
		var reader = new BufferedReader("@ai_aggressiveness = 70");
		var instance = new TestParser();
		instance.ParseStream(reader);
		var variable = Assert.Single(reader.Variables);
		Assert.Equal("ai_aggressiveness", variable.Key);
		Assert.Equal(70, variable.Value);
	}
	[Fact]
	public void VariableRegexDoesNotMatchInterpolatedExpressions() {
		var reader = new BufferedReader("@[100-ai_aggressiveness] = 70");
		var instance = new TestParser();
		instance.ParseStream(reader);
		Assert.Empty(reader.Variables);
	}

	[Fact]
	public void InterpolatedExpressionRegexMatchesInterpolatedExpressions() {
		Assert.Matches(CommonRegexes.InterpolatedExpression, "@[100-ai_aggressiveness]");
	}
	[Fact]
	public void InterpolatedExpressionRegexMatchesVariables() {
		Assert.Matches(CommonRegexes.InterpolatedExpression, "@ai_aggressiveness");
	}

	[Fact]
	public void CatchallRegexMatchesStrings() {
		Assert.Matches(CommonRegexes.Catchall, "1234-abcd");
	}

	[Fact]
	public void CatchallRegexMatchesQuotedStrings() {
		Assert.Matches(CommonRegexes.Catchall, "\"1234-abcd\"");
	}

	[Fact]
	public void CatchallRegexDoesNotMatchCurlyBrackets() {
		Assert.DoesNotMatch(CommonRegexes.Catchall, "1234-abcd{");
		Assert.DoesNotMatch(CommonRegexes.Catchall, "1234-abcd}");
	}

	[Fact]
	public void CatchallRegexMatchesQuotedCurlyBrackets() {
		Assert.Matches(CommonRegexes.Catchall, "\"1234-abcd{\"");
		Assert.Matches(CommonRegexes.Catchall, "\"1234-abcd}\"");
	}

	[Fact]
	public void CatchallRegexMatchesInternalQuotes() {
		Assert.Matches(CommonRegexes.Catchall, @"1234-""abcd");
	}

	[Fact]
	public void CatchallRegexMatchesQuotedInternalQuotes() {
		Assert.Matches(CommonRegexes.Catchall, @"""1234-""abcd""");
	}

	[Fact]
	public void CatchallRegexDoesNotMatchQuestionSign() {
		Assert.DoesNotMatch(CommonRegexes.Catchall, "1234-abcd?");
	}

	[Fact]
	public void CatchallRegexDoesNotMatchEquals() {
		Assert.DoesNotMatch(CommonRegexes.Catchall, "1234-abcd=");
	}

	[Fact]
	public void CatchallRegexMatchesQuotedEquals() {
		Assert.Matches(CommonRegexes.Catchall, @"""1234-abcd=""");
	}

	[Fact]
	public void IntegerRegexMatchesIntegers() {
		Assert.Matches(CommonRegexes.Integer, "123456");
	}

	[Fact]
	public void IntegerRegexMatchesNegativeIntegers() {
		Assert.Matches(CommonRegexes.Integer, "-123456");
	}

	[Fact]
	public void IntegerRegexDoesNotMatchQuotedIntegers() {
		Assert.DoesNotMatch(CommonRegexes.Integer, "\"123456\"");
	}

	[Fact]
	public void IntegerRegexDoesNotMatchFloats() {
		Assert.DoesNotMatch(CommonRegexes.Integer, "123.456");
	}

	[Fact]
	public void IntegerRegexDoesNotMatchStrings() {
		Assert.DoesNotMatch(CommonRegexes.Integer, "a123456");
		Assert.DoesNotMatch(CommonRegexes.Integer, "123456a");
	}

	[Fact]
	public void QuotedIntegerRegexMatchesIntegers() {
		Assert.Matches(CommonRegexes.QuotedInteger, "\"123456\"");
	}

	[Fact]
	public void QuotedIntegerRegexMatchesNegativeIntegers() {
		Assert.Matches(CommonRegexes.QuotedInteger, "\"-123456\"");
	}

	[Fact]
	public void QuotedIntegerRegexDoesNotMatchUnquotedIntegers() {
		Assert.DoesNotMatch(CommonRegexes.QuotedInteger, "123456");
	}

	[Fact]
	public void QuotedIntegerRegexesDoesNotMatchFloats() {
		Assert.DoesNotMatch(CommonRegexes.QuotedInteger, "\"123.456\"");
	}

	[Fact]
	public void QuotedIntegerRegexDoesNotMatchStrings() {
		Assert.DoesNotMatch(CommonRegexes.QuotedInteger, "\"a123456\"");
		Assert.DoesNotMatch(CommonRegexes.QuotedInteger, "\"123456a\"");
	}

	[Fact]
	public void FloatRegexMatchesFloats() {
		Assert.Matches(CommonRegexes.Float, "123.456");
	}

	[Fact]
	public void FloatRegexMatchesNegativeFloats() {
		Assert.Matches(CommonRegexes.Float, "-123.456");
	}

	[Fact]
	public void FloatRegexMatchesIntegers() {
		Assert.Matches(CommonRegexes.Float, "123456");
	}

	[Fact]
	public void FloatRegexDoesNotMatchQuotedFloats() {
		Assert.DoesNotMatch(CommonRegexes.Float, "\"123.456\"");
	}

	[Fact]
	public void FloatRegexDoesNotMatchStrings() {
		Assert.DoesNotMatch(CommonRegexes.Float, "a12345");
		Assert.DoesNotMatch(CommonRegexes.Float, "123456a");
	}

	[Fact]
	public void StringRegexMatchesStrings() {
		Assert.Matches(CommonRegexes.String, "1234-abcd");
	}

	[Fact]
	public void StringRegexDoesNotMatchQuotedStrings() {
		Assert.DoesNotMatch(CommonRegexes.String, "\"1234-abcd\"");
	}

	[Fact]
	public void StringRegexDoesNotMatchCurlyBrackets() {
		Assert.DoesNotMatch(CommonRegexes.String, "1234-abcd{");
		Assert.DoesNotMatch(CommonRegexes.String, "1234-abcd}");
	}

	[Fact]
	public void StringRegexDoesNotMatchBrackets() {
		Assert.DoesNotMatch(CommonRegexes.String, "1234-abcd[");
		Assert.DoesNotMatch(CommonRegexes.String, "1234-abcd]");
	}

	[Fact]
	public void StringRegexDoesNotMatchInternalQuotes() {
		Assert.DoesNotMatch(CommonRegexes.String, @"1234-abcd""");
	}

	[Fact]
	public void StringRegexDoesNotMatchEquals() {
		Assert.DoesNotMatch(CommonRegexes.String, "1234-abcd=");
	}

	[Fact]
	public void StringRegexMatchesSingleCharacters() {
		Assert.Matches(CommonRegexes.String, "a");
		Assert.Matches(CommonRegexes.String, "1");
	}

	[Fact]
	public void StringRegexDoesNotMatchVariables() {
		Assert.DoesNotMatch(CommonRegexes.String, "@variable");
	}

	[Fact]
	public void QuotedStringRegexMatchesQuotedStrings() {
		Assert.Matches(CommonRegexes.QuotedString, @"""1234-abcd""");
	}

	[Fact]
	public void QuotedStringRegexMatchesCurlyBrackets() {
		Assert.Matches(CommonRegexes.QuotedString, @"""1234-abcd{""");
		Assert.DoesNotMatch(CommonRegexes.QuotedString, "1234-abcd}");
	}

	[Fact]
	public void QuotedStringRegexMatchesBrackets() {
		Assert.Matches(CommonRegexes.QuotedString, @"""1234-abcd[""");
		Assert.DoesNotMatch(CommonRegexes.QuotedString, "1234-abcd]");
	}

	[Fact]
	public void QuotedStringRegexDoesNotMatchInternalQuotes() {
		Assert.DoesNotMatch(CommonRegexes.QuotedString, @"1234-abcd""");
	}

	[Fact]
	public void QuotedStringRegexMatchesQuotedEquals() {
		Assert.Matches(CommonRegexes.QuotedString, @"""1234-abcd=""");
	}

	[Fact]
	public void QuotedStringRegexMatchesEscapedQuotes() {
		Assert.Matches(CommonRegexes.QuotedString, @"""a\""b""");
		Assert.Matches(CommonRegexes.QuotedString, @"""More \""This is you\"" Flavor""");
		Assert.Matches(CommonRegexes.QuotedString, @"""C:\Program Files\Steam""");
		Assert.Matches(CommonRegexes.QuotedString, @"""a\\""");
	}

	[Fact]
	public void QuotedStringRegexDoesNotMatchUnescapedInternalQuotes() {
		Assert.DoesNotMatch(CommonRegexes.QuotedString, @"""a""b""");
		Assert.DoesNotMatch(CommonRegexes.QuotedString, @"""a\""");
		Assert.DoesNotMatch(CommonRegexes.QuotedString, @"""C:\path\""");
		Assert.DoesNotMatch(CommonRegexes.QuotedString, "\"multi\nline\"");
	}

	[Theory]
	[InlineData("1.5", true)]
	[InlineData("-12.34", true)]
	[InlineData("\"12.34\"", true)]
	[InlineData("12x34", false)]
	[InlineData("1:2", false)]
	[InlineData("\"12x34\"", false)]
	public void FloatRegexNeedsADotBetweenTheDigits(string lexeme, bool expected) {
		Regex regex = lexeme.StartsWith('"') ? CommonRegexes.QuotedFloat : CommonRegexes.Float;

		Assert.Equal(expected, ParserMatches(regex, lexeme));
	}

	[Fact]
	public void CaretIsAnOrdinaryCharacterInCatchallAndStringRegexes() {
		Assert.True(ParserMatches(CommonRegexes.Catchall, "a^b"));
		Assert.True(ParserMatches(CommonRegexes.String, "a^b"));
		Assert.False(ParserMatches(CommonRegexes.Catchall, "a?b"));
		Assert.False(ParserMatches(CommonRegexes.String, "a[b"));
		Assert.False(ParserMatches(CommonRegexes.String, "a]b"));
	}

	[Fact]
	public void StringRegexDoesNotMatchInternalDelimiters() {
		Assert.DoesNotMatch(CommonRegexes.String, "a[b");
		Assert.DoesNotMatch(CommonRegexes.String, "a]b");
		Assert.DoesNotMatch(CommonRegexes.String, @"a""b");
		Assert.DoesNotMatch(CommonRegexes.String, "two words");
		Assert.False(CommonRegexMatchers.IsString("a[b"));
		Assert.False(CommonRegexMatchers.IsString("a]b"));
		Assert.False(CommonRegexMatchers.IsString(@"a""b"));
		Assert.False(CommonRegexMatchers.IsString("two words"));
	}

	// Whether a parser with only this regex registered hands the lexeme to it, like the C++ parserMatches helper.
	private static bool ParserMatches(Regex regex, string lexeme) {
		var matched = false;
		var parser = new Parser();
		parser.RegisterRegex(regex, (_, _) => matched = true);
		parser.ParseStream(new BufferedReader(lexeme));
		return matched;
	}

	[Fact]
	public void DateRegexMatchesDates() {
		Assert.Matches(CommonRegexes.Date, "1918.11.11");
		Assert.Matches(CommonRegexes.Date, "-1918.11.11");
	}

	[Fact]
	public void DateRegexMatchesIncompleteDates() {
		Assert.Matches(CommonRegexes.Date, "1918.11.");
		Assert.Matches(CommonRegexes.Date, "1918.11");
		Assert.Matches(CommonRegexes.Date, "1918.");
		Assert.Matches(CommonRegexes.Date, "1918");

		Assert.Matches(CommonRegexes.Date, "-1918.11.");
		Assert.Matches(CommonRegexes.Date, "-1918.11");
		Assert.Matches(CommonRegexes.Date, "-1918.");
		Assert.Matches(CommonRegexes.Date, "-1918");
	}

	[Fact]
	public void DateRegexDoesNotMatchDatesWithCharacters() {
		Assert.DoesNotMatch(CommonRegexes.Date, "1918a.11.11");
		Assert.DoesNotMatch(CommonRegexes.Date, "1918.11a.11");
		Assert.DoesNotMatch(CommonRegexes.Date, "1918.11.11a");
	}
}