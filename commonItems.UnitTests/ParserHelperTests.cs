using commonItems.Mods;
using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace commonItems.UnitTests;

[Collection("Sequential")]
[CollectionDefinition("Sequential", DisableParallelization = true)]
public sealed class ParserHelperTests {
	private const string GameRoot = "TestFiles/CK3/game";
	private static readonly List<Mod> mods = [new("Cool Mod", "TestFiles/mod/themod")];
	private readonly ModFilesystem modFS = new(GameRoot, mods);

	[Fact]
	public void IgnoreItemIgnoresSimpleText() {
		var input = new BufferedReader("ignore_me More text");
		ParserHelpers.IgnoreItem(input);
		Assert.Equal("More text", input.ReadToEnd());
	}

	[Fact]
	public void IgnoreItemIgnoresAssignedText() {
		var input = new BufferedReader("= ignore_me More text");
		ParserHelpers.IgnoreItem(input);
		Assert.Equal("More text", input.ReadToEnd());
	}

	[Fact]
	public void IgnoreItemIgnoresBracedItem() {
		var input = new BufferedReader("= { { ignore_me } } More text");
		ParserHelpers.IgnoreItem(input);
		Assert.Equal(" More text", input.ReadToEnd());
	}

	[Fact]
	public void IgnoreItemIgnoresAssignedBracedItem() {
		var input = new BufferedReader("= { { ignore_me } } More text");
		ParserHelpers.IgnoreItem(input);
		Assert.Equal(" More text", input.ReadToEnd());
	}

	[Fact]
	public void IgnoreItemIgnoresItemWithEscapedQuote() {
		var input = new BufferedReader("= \\\"ignore_me\" More text");
		ParserHelpers.IgnoreItem(input);
		Assert.Equal("More text", input.ReadToEnd());
	}

	[Fact]
	public void IgnoreItemIgnoresBracedItemWithEscapedQuote() {
		var input = new BufferedReader("= { \\\"ignore_me\" } More text");
		ParserHelpers.IgnoreItem(input);
		Assert.Equal(" More text", input.ReadToEnd());
	}

	[Fact]
	public void IgnoreItemClosesAStringAfterAnEscapedBackslash() {
		// The doubled backslash is an escaped backslash, not an escaped quote, so the brace after the quote closes the block.
		var reader = new BufferedReader("""= { a = "x\\" } More text""");
		ParserHelpers.IgnoreItem(reader);
		Assert.Equal(" More text", reader.ReadToEnd());
	}

	[Fact]
	public void IgnoreItemKeepsTheQuoteEscapedByAnOddRunOfBackslashes() {
		var reader = new BufferedReader("""= { a = "x\\\" }" } More text""");
		ParserHelpers.IgnoreItem(reader);
		Assert.Equal(" More text", reader.ReadToEnd());
	}

	[Fact]
	public void IgnoreItemHandlesABackslashRunAcrossTheReadBufferBoundary() {
		// The reader buffers 1024 characters at a time; the doubled backslash straddles that boundary.
		var reader = new BufferedReader("= { a = \"" + new string('x', 1014) + "\\\\" + "\" } More text");
		ParserHelpers.IgnoreItem(reader);
		Assert.Equal(" More text", reader.ReadToEnd());
	}

	[Fact]
	public void IgnoreItemIgnoresAssignedBracedItemOnExistsEquals() {
		var input = new BufferedReader("?= { { ignore_me } } More text");
		ParserHelpers.IgnoreItem(input);
		Assert.Equal(" More text", input.ReadToEnd());
	}

	[Fact]
	public void IgnoreItemIgnoresUnclosedBlockInTheEnd() {
		var reader = new BufferedReader("= { ignore_me=");
		ParserHelpers.IgnoreItem(reader);
		Assert.True(reader.EndOfStream);
	}

	// The reader buffers 1024 characters at a time; these blocks are long enough that quotes, escapes, comments and
	// raw literals fall on both sides of buffer boundaries.
	private static string LongBlockContent() {
		var sb = new System.Text.StringBuilder();
		for (var i = 0; i < 300; ++i) {
			sb.Append('k').Append(i).Append(" = \"v \\\" } ").Append(i).Append("\" # { comment }").Append('\n');
			sb.Append('\t').Append('x').Append(i).Append(" = R\"(raw } \"q\" {)\" y = @[a + ").Append(i).Append("] z = { 1 2 } w=\"a\"").Append('\r').Append('\n');
		}
		return sb.ToString();
	}

	[Fact]
	public void IgnoreItemIgnoresBlockLongerThanTheReadBuffer() {
		var reader = new BufferedReader("= {\n" + LongBlockContent() + "} More text");
		ParserHelpers.IgnoreItem(reader);
		Assert.Equal(" More text", reader.ReadToEnd());
	}

	[Fact]
	public void IgnoreItemIgnoresBlockAfterPushedBackCharacters() {
		var reader = new BufferedReader("key={ a = \"}\" } More text");
		Assert.Equal("key", Parser.GetNextLexeme(reader)); // pushes the "=" back
		ParserHelpers.IgnoreItem(reader);
		Assert.Equal(" More text", reader.ReadToEnd());
	}

	[Fact]
	public void IgnoreItemTreatsBracketOutsideInterpolationAsOrdinaryText() {
		var reader = new BufferedReader("= { a[b } More text");

		ParserHelpers.IgnoreItem(reader);

		Assert.Equal(" More text", reader.ReadToEnd());
	}

	[Fact]
	public void IgnoreItemIgnoresUnclosedQuoteInTheEnd() {
		var reader = new BufferedReader("= { a = \"no closing quote }");
		ParserHelpers.IgnoreItem(reader);
		Assert.True(reader.EndOfStream);
	}

	[Fact]
	public void IgnoreItemCountsQuoteAfterTokenAsPartOfToken() {
		// The quote in ab"c does not open a string, so the brace after it closes the block.
		var reader = new BufferedReader("= { ab\"c } More text");
		ParserHelpers.IgnoreItem(reader);
		Assert.Equal(" More text", reader.ReadToEnd());
	}

	[Fact]
	public void IgnoreItemIgnoresBracedItemWithQuotedBraces() {
		var reader = new BufferedReader("= { text = \"ignore { these } braces\" nested = { value = 1 } } More text");
		ParserHelpers.IgnoreItem(reader);
		Assert.Equal(" More text", reader.ReadToEnd());
	}

	[Fact]
	public void IgnoreItemIgnoresBracedItemWithQuotedBracesRightAfterQuotedString() {
		// Like the lexer, a closing quote ends the token, so "{" right after "a" is a quoted string of its own.
		var reader = new BufferedReader("= { text = \"a\"\"{\" nested = { value = 1 } } More text");
		ParserHelpers.IgnoreItem(reader);
		Assert.Equal(" More text", reader.ReadToEnd());
	}

	[Fact]
	public void IgnoreItemIgnoresBracedItemWithLiteralQuoteRightAfterQuotedString() {
		var reader = new BufferedReader("= { text = \"a\"R\"(raw { brace)\" nested = { value = 1 } } More text");
		ParserHelpers.IgnoreItem(reader);
		Assert.Equal(" More text", reader.ReadToEnd());
	}

	[Fact]
	public void IgnoreItemIgnoresBracedItemWithQuotedBracesRightAfterQuotedStringClosingBrace() {
		// A closing brace in a quoted string that directly follows another quoted string must not end the block.
		var reader = new BufferedReader("= { text = \"a\"\"}\" nested = { value = 1 } } More text");
		ParserHelpers.IgnoreItem(reader);
		Assert.Equal(" More text", reader.ReadToEnd());
	}

	[Fact]
	public void IgnoreItemIgnoresBracedItemWithCommentedBraces() {
		var reader = new BufferedReader("= { text = value # } { comment braces\n nested = { value = 1 } } More text");
		ParserHelpers.IgnoreItem(reader);
		Assert.Equal(" More text", reader.ReadToEnd());
	}

	[Fact]
	public void IgnoreItemIgnoresBracedItemWithRawLiteralContainingBraces() {
		var reader = new BufferedReader("= { text = R\"(ignore { these } braces)\" nested = { value = 1 } } More text");
		ParserHelpers.IgnoreItem(reader);
		Assert.Equal(" More text", reader.ReadToEnd());
	}

	[Fact]
	public void IgnoreItemIgnoresBracedItemWithLiteralQuote() {
		// The brace and the closing parenthesis inside the literal must not affect the block.
		var reader = new BufferedReader("= { text = R\"(raw { ) } brace)\" nested = { value = 1 } } More text");
		ParserHelpers.IgnoreItem(reader);
		Assert.Equal(" More text", reader.ReadToEnd());
	}

	[Fact]
	public void IgnoreItemIgnoresBracedItemWithQuotedBracesRightAfterInterpolatedExpression() {
		// The closing bracket ends the token too, so "}" right after @[X] is a quoted string of its own.
		var reader = new BufferedReader("= { value = @[X]\"}\" nested = { value = 1 } } More text");
		ParserHelpers.IgnoreItem(reader);
		Assert.Equal(" More text", reader.ReadToEnd());
	}

	[Fact]
	public void IgnoreItemIgnoresBracedItemWithInterpolatedExpressionContainingBraces() {
		var reader = new BufferedReader("= { value = @[GetValue({ 1 2 3 })] nested = { value = 1 } } More text");
		ParserHelpers.IgnoreItem(reader);
		Assert.Equal(" More text", reader.ReadToEnd());
	}

	[Fact]
	public void IgnoreAndLogItemIgnoresAndLogsKeyword() {
		var output = new StringWriter();
		Console.SetOut(output);

		var reader = new BufferedReader("= { ignore_me = yes } More text");
		ParserHelpers.IgnoreAndLogItem(reader, "foo");

		Assert.Equal(" More text", reader.ReadToEnd());
		Assert.Contains("[DEBUG] Ignoring keyword: foo", output.ToString());
	}

	private sealed class Test1 : Parser {
		public string? value1;
		public string? value2;

		public Test1(BufferedReader bufferedReader) {
			RegisterKeyword("key1", reader => value1 = reader.GetString());
			RegisterKeyword("key2", reader => value2 = reader.GetString());
			this.IgnoreAndLogUnregisteredItems();
			ParseStream(bufferedReader);
		}
	}

	[Fact]
	public void IgnoreAndLogUnregisteredItemsLogsIgnoredKeyword() {
		var output = new StringWriter();
		Console.SetOut(output);

		var input = new BufferedReader("key1=val1 key2=val2 key3=mess");
		var test = new Test1(input);
		Assert.Equal("val1", test.value1);
		Assert.Equal("val2", test.value2);
		Assert.Contains("[DEBUG] Ignoring keyword: key3", output.ToString());
	}

	[Fact]
	public void IgnoreAndLogUnregisteredItemsIgnoresAndLogsUnregisteredItemsOnExistsEquals() {
		var output = new StringWriter();
		Console.SetOut(output);

		var input = new BufferedReader("key1?=val1 key2?=val2 key3?=mess");
		var test = new Test1(input);
		Assert.Equal("val1", test.value1);
		Assert.Equal("val2", test.value2);
		Assert.Contains("[DEBUG] Ignoring keyword: key3", output.ToString());
	}

	[Fact]
	public void GetIntsDefaultsToEmpty() {
		var reader = new BufferedReader(string.Empty);
		Assert.Empty(reader.GetInts());
	}

	[Fact]
	public void GetIntsAddsInts() {
		var reader = new BufferedReader("1 2 3");
		Assert.Equal([1, 2, 3], reader.GetInts());
	}

	[Fact]
	public void GetIntsAddsNegativeInts() {
		var reader = new BufferedReader("-1 -2 -3");
		Assert.Equal([-1, -2, -3], reader.GetInts());
	}

	[Fact]
	public void GetIntsAddsQuotedInts() {
		var reader = new BufferedReader("\"1\" \"2\" \"3\"");
		Assert.Equal([1, 2, 3], reader.GetInts());
	}

	[Fact]
	public void GetIntsAddsQuotedNegativeInts() {
		var reader = new BufferedReader("\"-1\" \"-2\" \"-3\"");
		Assert.Equal([-1, -2, -3], reader.GetInts());
	}

	[Fact]
	public void GetIntsAddsIntsFromBracedBlock() {
		var reader = new BufferedReader(" = {1 2 3} 4");
		Assert.Equal([1, 2, 3], reader.GetInts());
	}

	[Fact]
	public void GetIntGetsIntAfterEquals() {
		var reader = new BufferedReader(" = 1");
		Assert.Equal(1, reader.GetInt());
	}

	[Fact]
	public void GetIntGetsNegativeIntAfterEquals() {
		var reader = new BufferedReader(" = -1");
		Assert.Equal(-1, reader.GetInt());
	}

	[Fact]
	public void GetIntGetsQuotedIntAfterEquals() {
		var reader = new BufferedReader(" = \"-1\"");
		Assert.Equal(-1, reader.GetInt());
	}

	[Fact]
	public void GetIntLogsInvalidInput() {
		var output = new StringWriter();
		Console.SetOut(output);

		var reader = new BufferedReader("= foo");
		var theInteger = reader.GetInt();
		Assert.Contains("[WARN] Could not convert string foo to int!", output.ToString());
		Assert.Equal(0, theInteger);
	}

	[Fact]
	public void GetDoublesDefaultsToEmpty() {
		var reader = new BufferedReader(string.Empty);
		Assert.Empty(reader.GetDoubles());
	}

	[Fact]
	public void GetDoublesAddsDoubles() {
		var reader = new BufferedReader("1.25 2.5 3.75");
		Assert.Equal([1.25, 2.5, 3.75], reader.GetDoubles());
	}

	[Fact]
	public void GetDoublesAddsNegativeDoubles() {
		var reader = new BufferedReader("1.25 -2.5 -3.75");
		Assert.Equal([1.25, -2.5, -3.75], reader.GetDoubles());
	}

	[Fact]
	public void GetDoublesAddsQuotedDoubles() {
		var reader = new BufferedReader("\"1.25\" \"2.5\" \"3.75\"");
		Assert.Equal([1.25, 2.5, 3.75], reader.GetDoubles());
	}

	[Fact]
	public void GetDoublesAddsQuotedNegativeDoubles() {
		var reader = new BufferedReader("\"1.25\" \"-2.5\" \"-3.75\"");
		Assert.Equal([1.25, -2.5, -3.75], reader.GetDoubles());
	}

	[Fact]
	public void GetDoublesAddsDoublesFromBracedBlock() {
		var reader = new BufferedReader(" = {1.25 2.5 3.75} 4.5");
		Assert.Equal([1.25, 2.5, 3.75], reader.GetDoubles());
	}

	[Fact]
	public void GetFloatsDefaultsToEmpty() {
		var reader = new BufferedReader(string.Empty);
		Assert.Empty(reader.GetFloats());
	}

	[Fact]
	public void GetFloatsAddsFloats() {
		var reader = new BufferedReader("1.25 2.5 3.75");
		Assert.Equal([1.25f, 2.5f, 3.75f], reader.GetFloats());
	}

	[Fact]
	public void GetFloatsAddsNegativeFloats() {
		var reader = new BufferedReader("1.25 -2.5 -3.75");
		Assert.Equal([1.25f, -2.5f, -3.75f], reader.GetFloats());
	}

	[Fact]
	public void GetFloatsAddsQuotedFloats() {
		var reader = new BufferedReader("\"1.25\" \"2.5\" \"3.75\"");
		Assert.Equal([1.25f, 2.5f, 3.75f], reader.GetFloats());
	}

	[Fact]
	public void GetFloatsAddsQuotedNegativeFloats() {
		var reader = new BufferedReader("\"1.25\" \"-2.5\" \"-3.75\"");
		Assert.Equal(new[] {1.25f, -2.5f, -3.75f}, reader.GetFloats());
	}

	[Fact]
	public void GetFloatsAddsFloatsFromBracedBlock() {
		var reader = new BufferedReader(" = {1.25 2.5 3.75} 4.5");
		Assert.Equal(new[] {1.25f, 2.5f, 3.75f}, reader.GetFloats());
	}

	[Fact]
	public void GetDoubleGetsDoubleAfterEquals() {
		var reader = new BufferedReader(" = 1.25");
		Assert.Equal(1.25, reader.GetDouble());
	}

	[Fact]
	public void GetDoubleGetsQuotedDoubleAfterEquals() {
		var reader = new BufferedReader(" = \"1.25\"");
		Assert.Equal(1.25, reader.GetDouble());
	}

	[Fact]
	public void GetDoubleLogsNotMatchingInput() {
		var output = new StringWriter();
		Console.SetOut(output);

		var reader = new BufferedReader("= \"345.345 foo\"");
		var theDouble = reader.GetDouble();
		Assert.Contains("[WARN] Could not convert string 345.345 foo to double!", output.ToString());
		Assert.Equal(0, theDouble);
	}

	[Fact]
	public void GetDoubleCanBeUsedWithExpressions() {
		var reader = new BufferedReader("= @[variable - 2]");
		reader.Variables.Add("variable", 42.5);

		Assert.Equal(40.5, reader.GetDouble());
	}

	[Fact]
	public void GetDoubleCanBeUsedWithScriptValues() {
		var scriptValues = new ScriptValueCollection();
		scriptValues.LoadScriptValues(modFS, new Defines());
		var reader = new BufferedReader(" = mod_value");
		Assert.Equal(3.2, reader.GetDouble(scriptValues));
	}

	[Fact]
	public void GetDoubleWithScriptValuesLogsAndReturnsZeroForUnknownValue() {
		var output = new StringWriter();
		var originalOut = Console.Out;
		Console.SetOut(output);

		var scriptValues = new ScriptValueCollection();
		scriptValues.LoadScriptValues(modFS, new Defines());
		var reader = new BufferedReader(" = not_a_script_value");

		double theDouble;
		try {
			theDouble = reader.GetDouble(scriptValues);
		} finally {
			Console.SetOut(originalOut);
		}

		Assert.Contains("[WARN] Could not convert string not_a_script_value to double!", output.ToString());
		Assert.Equal(0, theDouble);
	}

	[Fact]
	public void GetFloatGetsFloatAfterEquals() {
		var reader = new BufferedReader(" = 1.25");
		Assert.Equal(1.25f, reader.GetFloat());
	}

	[Fact]
	public void GetFloatGetsQuotedFloatAfterEquals() {
		var reader = new BufferedReader(" = \"1.25\"");
		Assert.Equal(1.25f, reader.GetFloat());
	}

	[Fact]
	public void GetFloatLogsNotMatchingInput() {
		var output = new StringWriter();
		Console.SetOut(output);

		var reader = new BufferedReader("= \"345.345 foo\"");
		var theFloat = reader.GetFloat();
		Assert.Contains("[WARN] Could not convert string 345.345 foo to float!", output.ToString());
		Assert.Equal(0, theFloat);
	}

	[Fact]
	public void GetFloatCanBeUsedWithExpressions() {
		var reader = new BufferedReader("= @[variable - 2]");
		reader.Variables.Add("variable", 42.5);

		Assert.Equal(40.5f, reader.GetFloat());
	}

	[Fact]
	public void GetFloatCanBeUsedWithScriptValues() {
		var scriptValues = new ScriptValueCollection();
		scriptValues.LoadScriptValues(modFS, new Defines());
		var reader = new BufferedReader(" = mod_value");
		Assert.Equal(3.2f, reader.GetFloat(scriptValues));
	}

	[Fact]
	public void GetFloatWithScriptValuesLogsAndReturnsZeroForUnknownValue() {
		var output = new StringWriter();
		var originalOut = Console.Out;
		Console.SetOut(output);

		var scriptValues = new ScriptValueCollection();
		scriptValues.LoadScriptValues(modFS, new Defines());
		var reader = new BufferedReader(" = not_a_script_value");

		float theFloat;
		try {
			theFloat = reader.GetFloat(scriptValues);
		} finally {
			Console.SetOut(originalOut);
		}

		Assert.Contains("[WARN] Could not convert string not_a_script_value to float!", output.ToString());
		Assert.Equal(0, theFloat);
	}

	[Fact]
	public void GetFloatsAddsFloatsFromExpressions() {
		var reader = new BufferedReader("= @[variable - 2]");
		reader.Variables.Add("variable", 42.5);

		Assert.Equal(new[] { 40.5f }, reader.GetFloats());
	}

	[Fact]
	public void GetStringReturnsEmptyStringForUndefinedVariable() {
		var reader = new BufferedReader(" = @missing_variable");

		Assert.Equal(string.Empty, reader.GetString());
	}

	[Fact]
	public void GetStringsDefaultsToEmptyList() {
		var reader = new BufferedReader(string.Empty);
		Assert.Empty(reader.GetStrings());
	}

	[Fact]
	public void GetStringsAddsStrings() {
		var reader = new BufferedReader("foo bar baz");
		Assert.Equal(["foo", "bar", "baz"], reader.GetStrings());
	}

	[Fact]
	public void GetStringsAddsQuotedStrings() {
		var reader = new BufferedReader("\"foo\" \"bar\" \"baz\"");
		Assert.Equal(["foo", "bar", "baz"], reader.GetStrings());
	}

	[Fact]
	public void GetStringsAddsStringsFromBracedBlock() {
		var reader = new BufferedReader(" = { foo bar baz } qux");
		Assert.Equal(["foo", "bar", "baz"], reader.GetStrings());
	}

	[Fact]
	public void GetStringsAddsSingleCharacterStrings() {
		var reader = new BufferedReader("a b c x y z");
		Assert.Equal(["a", "b", "c", "x", "y", "z"], reader.GetStrings());
	}

	[Fact]
	public void GetStringGetsSingleCharacterString() {
		var reader = new BufferedReader(" = f");
		Assert.Equal("f", reader.GetString());
	}

	[Fact]
	public void GetStringGetsStringAfterEquals() {
		var reader = new BufferedReader(" = foo");
		Assert.Equal("foo", reader.GetString());
	}

	[Fact]
	public void GetStringGetsQuotedStringAfterEquals() {
		var reader = new BufferedReader(" = \"foo\"");
		Assert.Equal("foo", reader.GetString());
	}

	[Fact]
	public void GetStringGetsQuotedCurly() {
		string input = " = \"{\" ";
		var reader = new BufferedReader(input);
		string theString = reader.GetString();
		Assert.Equal("{", theString);

		input = " = \"}\" ";
		reader = new BufferedReader(input);
		theString = reader.GetString();
		Assert.Equal("}", theString);
	}

	[Fact]
	public void GetStringLogsErrorOnTokenNotFound() {
		var output = new StringWriter();
		Console.SetOut(output);
		var reader = new BufferedReader(" =");
		_ = reader.GetString();
		Assert.Contains("[ERROR] GetString: next token not found!", output.ToString());
	}

	[Fact]
	public void GetStringHandlesEscapedQuotesCorrectly() {
		const string input = @"= ""Predrag \""Peja\"" Stojaković""";
		var reader = new BufferedReader(input);
		string theString = reader.GetString();
		Assert.Equal("Predrag \\\"Peja\\\" Stojaković", theString);
	}

	[Fact]
	public void GetStringGetsStringWithQuestionMark() {
		var reader = new BufferedReader("= var:war_propaganda_cost?75");
		Assert.Equal("var:war_propaganda_cost?75", reader.GetString());
	}

	[Fact]
	public void GetCharGetsFirstCharAfterEquals() {
		var reader = new BufferedReader(" = foo");
		Assert.Equal('f', reader.GetChar());
	}

	[Fact]
	public void GetCharGetsFirstCharFromQuotedStringAfterEquals() {
		var reader = new BufferedReader(" = \"foo\"");
		Assert.Equal('f', reader.GetChar());
	}

	[Fact]
	public void GetCharLogsErrorOnTokenNotFound() {
		var output = new StringWriter();
		Console.SetOut(output);
		var reader = new BufferedReader(" =");
		char c = reader.GetChar();
		Assert.Contains("[ERROR] GetChar: next token not found!", output.ToString());
		Assert.Equal('\0', c);
	}

	[Fact]
	public void AssignmentItemsWithinBracesToKeyValuePairs() {
		var reader = new BufferedReader(
			" = {\n" +
			"\tid = 180\n" +
			"\ttype = 46\n" +
			"\ttype = 48\n" + // duplicates are allowed
			"}"
		);
		var assignments = reader.GetAssignments();

		var expectedAssignments = new List<KeyValuePair<string, string>> {
			new("id", "180"), new("type", "46"), new("type", "48"),
		};
		Assert.Equal(expectedAssignments, assignments);
	}

	[Fact]
	public void ExceptionIsThrownOnNullValueAssignment() {
		var reader = new BufferedReader(
			"\tid = 180\n" +
			"\ttype ="
		);
		var e = Assert.Throws<FormatException>(() => reader.GetAssignments());
		Assert.StartsWith("System.FormatException: Cannot assign null to type!", e.ToString());
	}

	private sealed class WrapperClass : Parser {
		private sealed class TestClass : Parser {
			public TestClass(BufferedReader reader) {
				RegisterKeyword("test", reader => test = reader.GetString().Equals("yes"));
				ParseStream(reader);
			}

			public bool test = false;
		}

		public WrapperClass(BufferedReader reader) {
			RegisterRegex("[a-z]", (reader, theKey) => {
				var newTest = new TestClass(reader);
				theMap[theKey] = newTest.test;
			});
			ParseStream(reader);
		}

		public readonly Dictionary<string, bool> theMap = [];
	}

	[Fact]
	public void ParseStreamSkipsMissingKeyInBraces() {
		var output = new StringWriter();
		Console.SetOut(output);

		var reader = new BufferedReader(@"a = { test = yes }\n
                b = { = yes }\n
                c = { test = yes }");
		var wrapper = new WrapperClass(reader);
		Assert.True(wrapper.theMap["a"]);
		Assert.False(wrapper.theMap["b"]);
		Assert.True(wrapper.theMap["c"]);
	}

	[Fact]
	public void IgnoreItemIgnoresSimpleColorWithColorSpace() {
		var reader1 = new BufferedReader("rgb {6 7 15} More text");
		var reader2 = new BufferedReader("hsv {0.1 1.0 0.6} More text");
		ParserHelpers.IgnoreItem(reader1);
		ParserHelpers.IgnoreItem(reader2);

		Assert.Equal(" More text", reader1.ReadToEnd());
		Assert.Equal(" More text", reader2.ReadToEnd());
	}

	[Fact]
	public void IgnoreItemIgnoresAssignedColorWithColorSpace() {
		var reader1 = new BufferedReader("= rgb {6 7 15} More text");
		var reader2 = new BufferedReader("= hsv {0.1 1.0 0.6} More text");
		ParserHelpers.IgnoreItem(reader1);
		ParserHelpers.IgnoreItem(reader2);

		Assert.Equal(" More text", reader1.ReadToEnd());
		Assert.Equal(" More text", reader2.ReadToEnd());
	}

	[Fact]
	public void IgnoreItemIgnoresRgbAndHsvStringsWithoutBreakingParsing() {
		var reader1 = new BufferedReader("= rgb next_parameter = 69 More text");
		var reader2 = new BufferedReader("= hsv next_parameter = 420 More text");
		ParserHelpers.IgnoreItem(reader1);
		ParserHelpers.IgnoreItem(reader2);

		Assert.Equal("next_parameter = 69 More text", reader1.ReadToEnd());
		Assert.Equal("next_parameter = 420 More text", reader2.ReadToEnd());
	}

	[Fact]
	public void IgnoreItemIgnoresQuotedRgbAndHsvStringsWithoutBreakingParsing() {
		var reader1 = new BufferedReader("= \"rgb\" next_parameter = 69 More text");
		var reader2 = new BufferedReader("= \"hsv\" next_parameter = 420 More text");
		ParserHelpers.IgnoreItem(reader1);
		ParserHelpers.IgnoreItem(reader2);

		Assert.Equal(" next_parameter = 69 More text", reader1.ReadToEnd());
		Assert.Equal(" next_parameter = 420 More text", reader2.ReadToEnd());
	}

	[Fact]
	public void IgnoreItemIgnoresHsv360AndUppercaseHsvColors() {
		var reader1 = new BufferedReader("= hsv360 { 205 60 60 } More text");
		var reader2 = new BufferedReader("= hsv360{ 20 80 80 } More text");
		var reader3 = new BufferedReader("= HSV { 0.1 1.0 0.6 } More text");
		ParserHelpers.IgnoreItem(reader1);
		ParserHelpers.IgnoreItem(reader2);
		ParserHelpers.IgnoreItem(reader3);

		Assert.Equal(" More text", reader1.ReadToEnd());
		Assert.Equal(" More text", reader2.ReadToEnd());
		Assert.Equal(" More text", reader3.ReadToEnd());
	}

	[Fact]
	public void IgnoreItemIgnoresHsv360StringsWithoutBreakingParsing() {
		var reader = new BufferedReader("= hsv360 next_parameter = 69 More text");
		ParserHelpers.IgnoreItem(reader);

		Assert.Equal("next_parameter = 69 More text", reader.ReadToEnd());
	}

	[Fact]
	public void IgnoredHsv360ColorDoesNotSwallowTheRestOfTheBlock() {
		var reader = new BufferedReader("color = hsv360{ 20 80 80 }\nunit_color = hsv360 { 0 0 100 }\ncountry_type = colonial\n");
		var definition = new Definition(reader);

		Assert.Equal("colonial", definition.CountryType);
	}

	private sealed class Definition : Parser {
		public Definition(BufferedReader reader) {
			RegisterKeyword("country_type", r => CountryType = r.GetString());
			RegisterRegex(CommonRegexes.Catchall, ParserHelpers.IgnoreItem);
			ParseStream(reader);
		}

		public string? CountryType { get; private set; }
	}

	[Fact]
	public void IgnoreItemIgnoresColorWithBraceOnItsOwnLine() {
		// Melted saves write colors as "color2=rgb", a newline, and the braces below.
		var reader = new BufferedReader("= rgb\n\t\t\t{\n\t\t\t\t216 164 43\n\t\t\t} More text");
		ParserHelpers.IgnoreItem(reader);

		Assert.Equal(" More text", reader.ReadLine());
	}

	[Fact]
	public void IgnoredColorWithBraceOnItsOwnLineDoesNotSwallowWhatComesAfterTheBlock() {
		// The braces left behind used to cost the block its closing brace, and the block went on to eat whatever followed it.
		var reader = new BufferedReader("= {\n\t\t\tcolor2=rgb\n\t\t\t{\n\t\t\t\t216 164 43\n\t\t\t}\n\t\t\tcountry_type=Real\n\t\t}\n\t\t7={\n\t\t\tcountry_type=Next\n\t\t}\n");
		var definition = new Definition(reader);

		Assert.Equal("Real", definition.CountryType);
		Assert.Equal("7={\n\t\t\tcountry_type=Next\n\t\t}", reader.ReadToEnd().Trim());
	}

	[Fact]
	public void GetLongGetsLongAfterEquals() {
		var reader = new BufferedReader(" = 123456789012345");

		Assert.Equal(123456789012345, reader.GetLong());
	}

	[Fact]
	public void GetLongGetsNegativeLongAfterEquals() {
		var reader = new BufferedReader(" = -123456789012345");

		Assert.Equal(-123456789012345, reader.GetLong());
	}

	[Fact]
	public void GetULongGetsULongAfterEquals() {
		var reader = new BufferedReader(" = 299792458000000000");

		Assert.Equal((ulong)299792458000000000, reader.GetULong());
	}

	[Fact]
	public void GetLongGetsQuotedLongAfterEquals() {
		var reader = new BufferedReader(@"= ""123456789012345""");

		Assert.Equal(123456789012345, reader.GetLong());
	}

	[Fact]
	public void GetLongGetsQuotedNegativeLongAfterEquals() {
		var reader = new BufferedReader(@"= ""-123456789012345""");

		Assert.Equal(-123456789012345, reader.GetLong());
	}

	[Fact]
	public void GetULongGetsQuotedUlongAfterEquals() {
		var reader = new BufferedReader(@"= ""123456789012345""");

		Assert.Equal((ulong)123456789012345, reader.GetULong());
	}

	[Fact]
	public void GetLongLogsInvalidInput() {
		var reader = new BufferedReader("= foo");

		var output = new StringWriter();
		Console.SetOut(output);
		var theLong = reader.GetLong();

		Assert.Contains("Could not convert string foo to long!", output.ToString());
		Assert.Equal(0, theLong);
	}

	[Fact]
	public void GetULongLogsInvalidInput() {
		var reader = new BufferedReader("= foo");

		var output = new StringWriter();
		Console.SetOut(output);

		var theULong = reader.GetULong();

		Assert.Contains("Could not convert string foo to ulong!", output.ToString());
		Assert.Equal((ulong)0, theULong);
	}

	[Fact]
	public void GetLongsDefaultsToEmpty() {
		var reader = new BufferedReader("");
		Assert.Empty(reader.GetLongs());
	}

	[Fact]
	public void GetULongsDefaultsToEmpty() {
		var reader = new BufferedReader("");
		Assert.Empty(reader.GetULongs());
	}

	[Fact]
	public void GetLongsAddsLongs() {
		var reader = new BufferedReader("123456789012345 234567890123456 345678901234567");

		var expectedLongs = new List<long> {123456789012345, 234567890123456, 345678901234567};
		Assert.Equal(expectedLongs, reader.GetLongs());
	}

	[Fact]
	public void GetLongsAddsNegativeLongs() {
		var reader = new BufferedReader("-123456789012345 -234567890123456 -345678901234567");

		var expectedLongs = new List<long> {-123456789012345, -234567890123456, -345678901234567};
		Assert.Equal(expectedLongs, reader.GetLongs());
	}

	[Fact]
	public void GetULongsAddsLongs() {
		var reader = new BufferedReader("299792458000000000 299792458000000304 256792458000000304");

		var expectedULongs = new List<ulong> {299792458000000000, 299792458000000304, 256792458000000304};
		Assert.Equal(expectedULongs, reader.GetULongs());
	}

	[Fact]
	public void GetLongsAddsQuotedLongs() {
		var reader = new BufferedReader(@"""123456789012345"" ""234567890123456"" ""345678901234567""");

		var expectedLongs = new List<long> {123456789012345, 234567890123456, 345678901234567};
		Assert.Equal(expectedLongs, reader.GetLongs());
	}

	[Fact]
	public void GetLongsAddsQuotedNegativeLongs() {
		var reader = new BufferedReader(@"""-123456789012345"" ""-234567890123456"" ""-345678901234567""");

		var expectedLongs = new List<long> {-123456789012345, -234567890123456, -345678901234567};
		Assert.Equal(expectedLongs, reader.GetLongs());
	}

	[Fact]
	public void GetULongsAddsQuotedLongs() {
		var reader = new BufferedReader(@"""299792458000000000"" ""299792458000000304"" ""256792458000000304""");

		var expectedULongs = new List<ulong> {299792458000000000, 299792458000000304, 256792458000000304};
		Assert.Equal(expectedULongs, reader.GetULongs());
	}

	[Fact]
	public void GetLongsAddsLongsFromBracedBlock() {
		var reader = new BufferedReader(" = {123456789012345 234567890123456 345678901234567} 456789012345678");

		var expectedLongs = new List<long> {123456789012345, 234567890123456, 345678901234567};
		Assert.Equal(expectedLongs, reader.GetLongs());
	}

	[Fact]
	public void GetULongsAddsULongsFromBracedBlock() {
		var reader =
			new BufferedReader(" = {299792458000000000 299792458000000304 256792458000000304} 256796558000000304");

		var expectedULongs = new List<ulong> {299792458000000000, 299792458000000304, 256792458000000304};
		Assert.Equal(expectedULongs, reader.GetULongs());
	}

	[Theory]
	[InlineData("= yes", true)]
	[InlineData("= no", false)]
	public void GetBoolReturnsCorrectValue(string textToParse, bool expectedValue) {
		var reader = new BufferedReader(textToParse);
		Assert.Equal(expectedValue, reader.GetBool());
	}

	[Fact]
	public void GetBoolThrowsExceptionWhenValueFormatIsInvalid() {
		var reader = new BufferedReader("= perhaps");
		var e = Assert.Throws<FormatException>(() => reader.GetBool());
		Assert.Contains("Text representation of bool should be \"yes\" or \"no\", not \"perhaps\"!", e.ToString());
	}

	private sealed class TypeClass : Parser {
		public string? str;
		public int integer;
		public long longInt;
		public ulong ulongInt;
		public double d;
		public List<string> strings = [];
		public List<int> ints = [];
		public List<long> longs = [];
		public List<ulong> ulongs = [];
		public List<double> doubles = [];
		public List<KeyValuePair<string, string>> assignments = [];

		public TypeClass(BufferedReader reader) : base(implicitVariableHandling: true) {
			RegisterKeyword("str", r => str = r.GetString());
			RegisterKeyword("integer", r => integer = r.GetInt());
			RegisterKeyword("longInt", r => longInt = r.GetLong());
			RegisterKeyword("ulongInt", r => ulongInt = r.GetULong());
			RegisterKeyword("d", r => d = r.GetDouble());
			RegisterKeyword("strings", r => strings = r.GetStrings());
			RegisterKeyword("ints", r => ints = r.GetInts());
			RegisterKeyword("longs", r => longs = r.GetLongs());
			RegisterKeyword("ulongs", r => ulongs = r.GetULongs());
			RegisterKeyword("doubles", r => doubles = r.GetDoubles());
			RegisterKeyword("assignments", r => assignments = r.GetAssignments());

			ParseStream(reader);
		}
	}

	[Fact]
	public void CommonTypesWorkWithVariablesAndExpressions() {
		var reader = new BufferedReader(
			// variable definitions
			"@str_var = \"peep\"\n" +
			"@positive_var = 43\n" +
			"@negative_var = -3\n" +
			"@double_var = 0.35\n" +
			"\n" +
			// expression usage
			"str = @str_var\n" +
			"integer = @[negative_var+2]\n" +
			"longInt = @[negative_var + 2]\n" +
			"ulongInt = @[positive_var - 1]\n" +
			"d = @[double_var * 2]\n" +
			"strings = { beep @str_var }\n" +
			"ints = { 5 @[negative_var + 2] }\n" +
			"longs = { 5 @[negative_var + 2] }\n" +
			"ulongs = { 5 @[positive_var - 1] }\n" +
			"doubles = { 5 @[double_var * 2] }\n" +
			"assignments = { beep = @str_var }"
		);
		var instance = new TypeClass(reader);
		Assert.Equal("peep", instance.str);
		Assert.Equal(-1, instance.integer);
		Assert.Equal(-1, instance.longInt);
		Assert.Equal((ulong)42, instance.ulongInt);
		Assert.Equal(0.7d, instance.d, 8);
		Assert.Collection(instance.strings,
			item => Assert.Equal("beep", item),
			item => Assert.Equal("peep", item));
		Assert.Collection(instance.ints,
			item => Assert.Equal(5, item),
			item => Assert.Equal(-1, item));
		Assert.Collection(instance.longs,
			item => Assert.Equal(5, item),
			item => Assert.Equal(-1, item));
		Assert.Collection(instance.ulongs,
			item => Assert.Equal((ulong)5, item),
			item => Assert.Equal((ulong)42, item));
		Assert.Collection(instance.doubles,
			item => Assert.Equal(5, item),
			item => Assert.Equal(0.7, item, 8));
		var assignment = Assert.Single(instance.assignments);
		Assert.Equal("beep", assignment.Key);
		Assert.Equal("peep", assignment.Value);
	}
}