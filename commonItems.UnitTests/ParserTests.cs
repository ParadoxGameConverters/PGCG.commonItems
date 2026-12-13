using commonItems.Mods;
using AwesomeAssertions;
using System;
using System.Collections.Generic;
using System.IO;
using Xunit;
// ReSharper disable InconsistentNaming

namespace commonItems.UnitTests; 

[Collection("Sequential")]
[CollectionDefinition("Sequential", DisableParallelization = true)]
public sealed class ParserTests {
	[Fact]
	public void AbsorbBOMAbsorbsBOM() {
		var stream = new BufferedReader("\xEF\xBB\xBF" + "More text");
		Parser.AbsorbBOM(stream);
		Assert.Equal("More text", stream.ReadToEnd());
	}

	[Fact]
	public void AbsorbBOMDoesNotAbsorbNonBOM() {
		var stream = new BufferedReader("More text");
		Parser.AbsorbBOM(stream);
		Assert.Equal("More text", stream.ReadToEnd());
	}

	private sealed class Test : Parser {
		public string? key;
		public string? value;
		public Test(BufferedReader bufferedReader) {
			RegisterKeyword("key", (reader, k) => {
				key = k;
				value = reader.GetString();
			});
			ParseStream(bufferedReader);
		}
	}

	[Fact]
	public void KeywordsAreMatched() {
		var bufferedReader = new BufferedReader("key = value");
		var test = new Test(bufferedReader);
		Assert.Equal("key", test.key);
		Assert.Equal("value", test.value);
	}

	[Fact]
	public void KeywordsAreMatchedForExistsEquals() {
		var bufferedReader = new BufferedReader("key ?= value");
		var test = new Test(bufferedReader);
		Assert.Equal("key", test.key);
		Assert.Equal("value", test.value);
	}

	[Fact]
	public void KeywordsAreMatchedForExistsEqualsWithoutPrecedingWhitespace() {
		var bufferedReader = new BufferedReader("key?= value");
		var test = new Test(bufferedReader);
		Assert.Equal("key", test.key);
		Assert.Equal("value", test.value);
	}

	[Fact]
	public void QuotedKeywordsAreMatched() {
		var bufferedReader = new BufferedReader("\"key\" = value");
		var test = new Test(bufferedReader);
		Assert.Equal("\"key\"", test.key);
		Assert.Equal("value", test.value);
	}

	[Fact]
	public void WrongQuotedKeywordsAreMatched() {
		var bufferedReader = new BufferedReader("\"key_wrong\" = value");
		var test = new Test(bufferedReader);
		Assert.Null(test.key);
		Assert.Null(test.value);
	}

	private sealed class Test2 : Parser {
		public string key = "";
		public string? value;
		public Test2(BufferedReader bufferedReader) {
			RegisterKeyword("\"key\"", (reader, k) => {
				key = k;
				value = reader.GetString();
			});
			ParseStream(bufferedReader);
		}
	}

	[Fact]
	public void QuotedKeywordsAreQuotedlyMatched() {
		var bufferedReader = new BufferedReader("\"key\" = value");
		var test = new Test2(bufferedReader);
		Assert.Equal("\"key\"", test.key);
		Assert.Equal("value", test.value);
	}

	[Fact]
	public void QuotedValuesAreParsed() {
		var bufferedReader = new BufferedReader(@"key = ""value quote""");
		var test = new Test(bufferedReader);
		Assert.Equal("key", test.key);
		Assert.Equal("value quote", test.value);
	}

	[Fact]
	public void QuotedValuesWithEscapedQuotesAreParsed() {
		var bufferedReader = new BufferedReader(@"key = ""value \""quote\"" string""");
		var test = new Test(bufferedReader);
		Assert.Equal("key", test.key);
		Assert.Equal(@"value \""quote\"" string", test.value);
	}

	[Fact]
	public void LexerClosesAStringAfterAnEscapedBackslash() {
		// The doubled backslash is an escaped backslash, not an escaped quote, so the quote closes the string.
		var bufferedReader = new BufferedReader(@"key = ""value\\"" next = item");

		Assert.Equal("key", Parser.GetNextLexeme(bufferedReader));
		Assert.Equal("=", Parser.GetNextLexeme(bufferedReader));
		Assert.Equal(@"""value\\""", Parser.GetNextLexeme(bufferedReader));
		Assert.Equal("next", Parser.GetNextLexeme(bufferedReader));
	}

	[Fact]
	public void LexerKeepsTheQuoteEscapedByAnOddRunOfBackslashes() {
		var bufferedReader = new BufferedReader(@"key = ""value\\\"" still quoted"" next");

		Assert.Equal("key", Parser.GetNextLexeme(bufferedReader));
		Assert.Equal("=", Parser.GetNextLexeme(bufferedReader));
		Assert.Equal(@"""value\\\"" still quoted""", Parser.GetNextLexeme(bufferedReader));
		Assert.Equal("next", Parser.GetNextLexeme(bufferedReader));
	}

	[Fact]
	public void StringLiteralsAreParsed() {
		var bufferedReader = new BufferedReader(@"key = R""(value ""quote"" string)""");
		var test = new Test(bufferedReader);
		Assert.Equal("key", test.key);
		Assert.Equal(@"value ""quote"" string", test.value);
	}

	[Fact]
	public void WrongKeywordsAreIgnored() {
		var bufferedReader = new BufferedReader("wrongKey = value");
		var test = new Test(bufferedReader);
		Assert.True(string.IsNullOrEmpty(test.key));
		Assert.True(string.IsNullOrEmpty(test.value));
	}

	private sealed class Test3 : Parser {
		public string key = "";
		public string? value;
		public Test3(BufferedReader bufferedReader) {
			RegisterRegex("[key]+", (reader, k) => {
				key = k;
				value = reader.GetString();
			});
			ParseStream(bufferedReader);
		}
	}

	[Fact]
	public void RegexesAreMatched() {
		var bufferedReader = new BufferedReader("key = value");
		var test = new Test3(bufferedReader);
		Assert.Equal("key", test.key);
		Assert.Equal("value", test.value);
	}

	[Theory]
	[InlineData("key ?= value")]
	[InlineData("key?= value")] // no whitespace before ?=
	[InlineData("key ?=value")] // no whitespace after ?=
	public void RegexesAreMatchedOnExistsEquals(string input) {
		var bufferedReader = new BufferedReader(input);
		var test = new Test3(bufferedReader);
		Assert.Equal("key", test.key);
		Assert.Equal("value", test.value);
	}

	[Fact]
	public void QuotedRegexesAreMatched() {
		var bufferedReader = new BufferedReader("\"key\" = value");
		var test = new Test3(bufferedReader);
		Assert.Equal("\"key\"", test.key);
		Assert.Equal("value", test.value);
	}

	private sealed class Test4 : Parser {
		public string key = "";
		public string? value;
		public Test4(BufferedReader bufferedReader) {
			RegisterRegex("[k\"ey]+", (reader, k) => {
				key = k;
				value = reader.GetString();
			});
			ParseStream(bufferedReader);
		}
	}

	[Fact]
	public void QuotedRegexesAreQuotedlyMatched() {
		var bufferedReader = new BufferedReader("\"key\" = value");
		var test = new Test4(bufferedReader);
		Assert.Equal("\"key\"", test.key);
		Assert.Equal("value", test.value);
	}

	private sealed class TestRegexWithEscapedQuote : Parser {
		public string key = "";
		public string? value;
		public TestRegexWithEscapedQuote(BufferedReader bufferedReader) {
			RegisterRegex("[k\\\"\\\\ey]+", (reader, k) => {
				key = k;
				value = reader.GetString();
			});
			ParseStream(bufferedReader);
		}
	}

	[Fact]
	public void RegexMatchesKeysWithEscapedQuotes() {
		var bufferedReader = new BufferedReader("\"\\\"key\" = value");
		var test = new TestRegexWithEscapedQuote(bufferedReader);
		Assert.Equal("\"\\\"key\"", test.key);
		Assert.Equal("value", test.value);
	}

	[Fact]
	public void QuotedStringRegexMatchesKeysWithEscapedQuotes() {
		var keys = new List<string>();
		var values = new List<string>();
		var parser = new Parser();
		parser.RegisterRegex(CommonRegexes.QuotedString, (reader, key) => {
			keys.Add(key);
			values.Add(reader.GetStringOfItem().ToString());
		});

		parser.ParseStream(new BufferedReader("\"More \\\"This is you\\\" Flavor\"=\"mod/more_this_is_you_flavor.mod\""));

		Assert.Equal(["\"More \\\"This is you\\\" Flavor\""], keys);
		Assert.Equal(["\"mod/more_this_is_you_flavor.mod\""], values);
	}

	private sealed class Test5 : Parser {
		public string key = "";
		public string? value;
		public Test5(BufferedReader bufferedReader) {
			RegisterRegex(CommonRegexes.Catchall, (reader, k) => {
				key = k;
				value = reader.GetString();
			});
			ParseStream(bufferedReader);
		}
	}

	[Fact]
	public void CatchAllCatchesQuotedKeys() {
		var bufferedReader = new BufferedReader("\"key\" = value");
		var test = new Test5(bufferedReader);
		Assert.Equal("\"key\"", test.key);
		Assert.Equal("value", test.value);
	}

	[Fact]
	public void CatchAllCatchesQuotedKeysWithWhitespaceInside() {
		var bufferedReader = new BufferedReader("\"this\tis a\nkey\r\n\" = value");
		var test = new Test5(bufferedReader);
		Assert.Equal("\"this\tis a key \"", test.key);
		Assert.Equal("value", test.value);
	}

	[Fact]
	public void CatchAllCatchesQuotedKeysWithFigurativeCrapInside() {
		var bufferedReader = new BufferedReader("\"this = is a silly { key\t} \" = value");
		var test = new Test5(bufferedReader);
		Assert.Equal("\"this = is a silly { key\t} \"", test.key);
		Assert.Equal("value", test.value);
	}

	private sealed class Test6 : Parser {
		public uint keyCount = 0;
		public Test6(BufferedReader bufferedReader) {
			RegisterRegex(CommonRegexes.Catchall, sr => {
				++keyCount;
				ParserHelpers.IgnoreItem(sr);
			});
			ParseStream(bufferedReader);
		}
	}

	[Fact]
	public void SimpleDelegateRegexCanBeRegistered() {
		var bufferedReader = new BufferedReader("key = value key2 = value2 key3 = value3");
		var test = new Test6(bufferedReader);
		Assert.Equal((uint)3, test.keyCount);
	}

	[Fact]
	public void GetNextLexemeReadsLexemesLongerThanTheReadBuffer() {
		var longName = new string('a', 2000) + "_" + new string('b', 2000);
		var reader = new BufferedReader(new string(' ', 3000) + "\t\r\n" + longName + "=\"" + new string('c', 3000) + "\" next");

		Assert.Equal(longName, Parser.GetNextLexeme(reader));
		Assert.Equal("=", Parser.GetNextLexeme(reader));
		Assert.Equal("\"" + new string('c', 3000) + "\"", Parser.GetNextLexeme(reader));
		Assert.Equal("next", Parser.GetNextLexeme(reader));
	}

	[Fact]
	public void GetNextLexemeSkipsComments() {
		var reader = new BufferedReader("key1 = value1#this is a comment\n key2=value2");
		var lexeme1 = Parser.GetNextLexeme(reader);
		Assert.Equal("key1", lexeme1);
		var lexeme2 = Parser.GetNextLexeme(reader);
		Assert.Equal("=", lexeme2);
		var lexeme3 = Parser.GetNextLexeme(reader);
		Assert.Equal("value1", lexeme3);
		var lexeme4 = Parser.GetNextLexeme(reader);
		Assert.Equal("key2", lexeme4);
	}

	[Fact]
	public void LexerSkipsLoneHashThatEndsTheStream() {
		var reader = new BufferedReader("value #");

		Assert.Equal("value", Parser.GetNextTokenWithoutMatching(reader));
		Assert.Null(Parser.GetNextTokenWithoutMatching(reader));
		Assert.True(reader.EndOfStream);
	}

	[Fact]
	public void LexerKeepsHashInsideQuotes() {
		var reader = new BufferedReader("\"a # not a comment\" next");

		Assert.Equal("\"a # not a comment\"", Parser.GetNextTokenWithoutMatching(reader));
		Assert.Equal("next", Parser.GetNextTokenWithoutMatching(reader));
	}

	[Fact]
	public void LexerSkipsCommentsWithWindowsLineEndings() {
		var reader = new BufferedReader("first # a comment\r\nsecond # another one\r\n\r\nthird");

		Assert.Equal("first", Parser.GetNextTokenWithoutMatching(reader));
		Assert.Equal("second", Parser.GetNextTokenWithoutMatching(reader));
		Assert.Equal("third", Parser.GetNextTokenWithoutMatching(reader));
	}

	[Fact]
	public void LexerSkipsCommentsWithNonAsciiBytes() {
		// .NET strings are UTF-16, so the C++ test's invalid UTF-8 bytes become their code point equivalents.
		var reader = new BufferedReader("first # \u010D \u00FF \u0080\nsecond");

		Assert.Equal("first", Parser.GetNextTokenWithoutMatching(reader));
		Assert.Equal("second", Parser.GetNextTokenWithoutMatching(reader));
	}

	private sealed class CommentsTest : Parser {
		public readonly Dictionary<string, string> Values = new();

		public CommentsTest(BufferedReader reader) {
			RegisterRegex(CommonRegexes.Catchall, (r, keyword) => {
				if (keyword == "fourth") {
					foreach (var value in r.GetStrings()) {
						Values[keyword] = Values.GetValueOrDefault(keyword, string.Empty) + value + ";";
					}
				} else {
					Values[keyword] = r.GetString();
				}
			});
			ParseStream(reader);
		}
	}

	[Fact]
	public void CommentsAfterValuesAreSkipped() {
		var reader = new BufferedReader(
			"first = value # a comment with { a brace\n" +
			"second = \"quoted # not a comment\" # a comment with } a brace\n" +
			"third = # a comment between the equals and the value\n" +
			"\tvalue3\n" +
			"fourth = { # a comment after the opening brace\n" +
			"\tvalue4 # a comment after a block member\n" +
			"} # a comment after the closing brace\n" +
			"#"
		);

		var test = new CommentsTest(reader);

		Assert.Equal("value", test.Values["first"]);
		Assert.Equal("quoted # not a comment", test.Values["second"]);
		Assert.Equal("value3", test.Values["third"]);
		Assert.Equal("value4;", test.Values["fourth"]);
	}

	[Fact]
	public void LexerReturnsTokensLongerThanTheStreamBuffer() {
		var longToken = new string('x', 5000);
		var reader = new BufferedReader(longToken);

		Assert.Equal(longToken, Parser.GetNextTokenWithoutMatching(reader));
	}

	[Fact]
	public void LexerSkipsCommentsLongerThanTheStreamBuffer() {
		var reader = new BufferedReader("first # " + new string('c', 4000) + "\nsecond");

		Assert.Equal("first", Parser.GetNextTokenWithoutMatching(reader));
		Assert.Equal("second", Parser.GetNextTokenWithoutMatching(reader));
	}

	[Fact]
	public void LexerReportsEndOfStreamAfterTheLastToken() {
		var reader = new BufferedReader("token");

		Assert.Equal("token", Parser.GetNextTokenWithoutMatching(reader));
		Assert.True(reader.EndOfStream);
		Assert.Null(Parser.GetNextTokenWithoutMatching(reader));
	}

	[Fact]
	public void NewLineEndsLexeme() {
		var reader = new BufferedReader("lexeme\nlexeme2");
		var lexeme = Parser.GetNextLexeme(reader);
		Assert.Equal("lexeme", lexeme);
		lexeme = Parser.GetNextLexeme(reader);
		Assert.Equal("lexeme2", lexeme);
	}

	[Fact]
	public void OpeningBraceEndsLexeme() {
		var reader = new BufferedReader("lexeme{stuff}");
		var lexeme = Parser.GetNextLexeme(reader);
		Assert.Equal("lexeme", lexeme);
	}

	[Fact]
	public void LoneQuestionMarkIsALexeme() {
		var reader = new BufferedReader("? lexeme");

		Assert.Equal("?", Parser.GetNextLexeme(reader));
		Assert.Equal("lexeme", Parser.GetNextLexeme(reader));
	}

	[Fact]
	public void FileNotFoundIsLogged() {
		var output = new StringWriter();
		Console.SetOut(output);

		new Parser().ParseFile("missingFile.txt");
		Assert.Contains("[ERROR] Could not open missingFile.txt for parsing", output.ToString());
	}

	private sealed class FileTest : Parser {
		public string? value;
		public FileTest(string filename) {
			RegisterKeyword("key1", reader => value = reader.GetString());
			ParseFile(filename);
		}
	}

	[Fact]
	public void ParserCanParseFiles() {
		const string filename = "TestFiles/keyValuePair.txt";
		var value = new FileTest(filename).value;
		Assert.Equal("value1", value);
	}

	[Fact]
	public void ParseFileFreesUpFileRightAfterwards() {
		const string filePath = "TestFiles/ParseFileFreesUpFileRightAfterwards.txt";
		File.WriteAllText(filePath, "key1 = value1");
		var parser = new Parser();
		parser.ParseFile(filePath);
		File.Delete(filePath); // should not throw
	}

	[Fact]
	public void RegisteredRulesCanBeCleared() {
		const string filename = "TestFiles/keyValuePair.txt";
		var parser = new FileTest(filename);
		var value = parser.value;
		Assert.Equal("value1", value);

		parser.value = null;
		parser.ClearRegisteredRules();
		parser.ParseFile(filename);
		value = parser.value;
		Assert.Null(value);
	}

	private sealed class Test7 : Parser {
		public string? key;
		public string? value;
		public string? broken;
		public Test7(BufferedReader bufferedReader) {
			RegisterKeyword("key", (reader, k) => {
				key = k;
				value = reader.GetString();
			});
			RegisterKeyword("broken", (_, k) => broken = k);
			ParseStream(bufferedReader);
		}
	}

	[Fact]
	public void FastForwardTo0DepthStopsAtTheEndOfAnUnclosedBlock() {
		// The block is never closed, so the fast-forward reaches the end of the stream instead of brace depth 0.
		var bufferedReader = new BufferedReader("= { key = value = { broken }");
		var test = new Test7(bufferedReader);
		Assert.Equal("key", test.key);
		Assert.Equal("value", test.value);
		Assert.Null(test.broken);
		Assert.True(bufferedReader.EndOfStream);
	}

	[Fact]
	public void FastForwardTo0DepthWorksWithOpeningBrackets() {
		var bufferedReader = new BufferedReader("= { key = value = { broken } }");
		var test = new Test7(bufferedReader);
		Assert.Equal("key", test.key);
		Assert.Equal("value", test.value);
		Assert.Null(test.broken);
	}

	[Fact]
	public void BrokenTokenWarningStopsAtTheEndOfAnUnclosedBlock() {
		// A truncated file can leave the block open until the end of the stream.
		var bufferedReader = new BufferedReader("key = { a = b = { c");
		var output = new StringWriter();
		Console.SetOut(output);

		new Parser().ParseStream(bufferedReader);

		Assert.Contains("[WARN] Broken token syntax at =b={c", output.ToString());
		Assert.True(bufferedReader.EndOfStream);
	}

	private sealed class TestCountry(bool implicitVariableHandling = true) : Parser(implicitVariableHandling) {
		public string Name { get; private set; } = string.Empty;
		public double Prestige { get; private set; }

		public TestCountry(BufferedReader reader) : this(implicitVariableHandling: true) {
			RegisterKeyword("name", r => Name = r.GetString());
			RegisterKeyword("prestige", r => Prestige = r.GetDouble());
			ParseStream(reader);
		}
	}
	[Fact]
	public void ParserResolvesVariables() {
		var reader = new BufferedReader(
			"@best_country_on_earth_name = \"Roman Empire\"\n" +
			"name = @best_country_on_earth_name"
		);
		var country = new TestCountry(reader);
		Assert.Equal("Roman Empire", country.Name);
	}

	[Fact]
	public void ParserEvaluatesExpressions() {
		var reader = new BufferedReader(
			"@default_prestige = 50\n" +
			"prestige = @[default_prestige/2+10]"
		);
		var country = new TestCountry(reader);
		Assert.Equal(35, country.Prestige);
	}

	[Fact]
	public void InterpolatedExpressionsCanBeUsedInVariableValues() {
		var reader = new BufferedReader(
			"@cheap_cost_scale_addition_per_tier = 50\n" + // 50
			"@cheap_cost_base = 100\n" + // 100
			"@cheap_cost_tier_1 = @[cheap_cost_base]\n" + // 100
			"@cheap_cost_tier_2 = @[cheap_cost_tier_1 + cheap_cost_scale_addition_per_tier]"); // 150

		var parser = new Parser(implicitVariableHandling: true);
		parser.ParseStream(reader);

		Assert.Collection(reader.Variables,
			kvp => {
				Assert.Equal("cheap_cost_scale_addition_per_tier", kvp.Key);
				Assert.Equal(50, kvp.Value);
			},
			kvp => {
				Assert.Equal("cheap_cost_base", kvp.Key);
				Assert.Equal(100, kvp.Value);
			},
			kvp => {
				Assert.Equal("cheap_cost_tier_1", kvp.Key);
				Assert.Equal(100, kvp.Value);
			},
			kvp => {
				Assert.Equal("cheap_cost_tier_2", kvp.Key);
				Assert.Equal(150, kvp.Value);
			});
	}

	[Fact]
	public void ParserParsesGameFolderInVanillaAndMods() {
		const string gameRoot = "TestFiles/CK3/game";
		var mods = new List<Mod> { new("cool_mod", "TestFiles/mod/themod") };
		var modFS = new ModFilesystem(gameRoot, mods);

		var foundGovernments = new List<string>();
		var parser = new Parser();
		parser.RegisterRegex(CommonRegexes.String, (reader, govName) => {
			foundGovernments.Add(govName);
			ParserHelpers.IgnoreItem(reader);
		});

		parser.ParseGameFolder("common/governments", modFS, "txt", recursive: false);
		foundGovernments.Should().Equal(
			"tribal_modded", // mod_tribal_govs.txt in mod
			"tribal_federation" // vanilla_governments.txt in game
		);
	}

	[Fact]
	public void ParserRecursivelyParsesGameFolderInVanillaAndMods() {
		const string gameRoot = "TestFiles/CK3/game";
		var mods = new List<Mod> { new("cool_mod", "TestFiles/mod/themod") };
		var modFS = new ModFilesystem(gameRoot, mods);

		var foundGovernments = new List<string>();
		var parser = new Parser();
		parser.RegisterRegex(CommonRegexes.String, (reader, govName) => {
			foundGovernments.Add(govName);
			ParserHelpers.IgnoreItem(reader);
		});

		parser.ParseGameFolder("common/governments", modFS, "txt", recursive: true);

		foundGovernments.Should().Equal(
			"tribal_modded", // mod_tribal_govs.txt in mod
			"tribal_federation", // vanilla_governments.txt in game
			"constitutional_monarchy", // monarchy/mod_monarchy_govs.txt in mod
			"aristocratic_republic" // republic/republic_governments.txt in game
		);
	}

	[Fact]
	public void ParserParsesGameFileInVanillaAndMods() {
		const string gameRoot = "TestFiles/CK3/game";
		var mods = new List<Mod> {
			new("mod1", "TestFiles/mod/themod"),
			new("mod2", "TestFiles/mod/mod2"),
		};
		var modFS = new ModFilesystem(gameRoot, mods);

		var foundAreas = new List<string>();
		var parser = new Parser();
		parser.RegisterRegex(CommonRegexes.String, (reader, areaName) => {
			foundAreas.Add(areaName);
			ParserHelpers.IgnoreItem(reader);
		});

		parser.ParseGameFile("map_data/areas.txt", modFS);
		// File exists in game and mod1. Mod's version takes precedence.
		foundAreas.Should().Equal("themod_area");

		foundAreas.Clear();
		parser.ParseGameFile("map_data/areas2.txt", modFS);
		// File exists only in game.
		foundAreas.Should().Equal("vanilla1_area2");
	}

	[Fact]
	public void ParseFolderParsesOnlyFilesWithMatchingExtensions() {
		var parser = new Parser();

		var output = new StringWriter();
		Console.SetOut(output);

		parser.ParseFolder("TestFiles/mod", "mod", recursive: false, logFilePaths: true);
		string outputStr = output.ToString();

		string[] expectedFiles = ["brokenmod.mod", "brokenpacked.mod", "empty_mod_file.mod", "missingmod.mod", "packedmod.mod", "parseable_mod_file.mod", "themod.mod"];
		foreach (var expectedFile in expectedFiles) {
			Assert.Contains(expectedFile, outputStr);
		}

		string[] unexpectedFiles = ["brokenpacked.zip", "packedmod.zip"];
		foreach (var unexpectedFile in unexpectedFiles) {
			Assert.DoesNotContain(unexpectedFile, outputStr);
		}
	}

	[Fact]
	public void ParseGameFolderLogsFilePathsWhenRequested() {
		const string gameRoot = "TestFiles/CK3/game";
		var modFS = new ModFilesystem(gameRoot, new List<Mod>());

		var output = new StringWriter();
		var originalOut = Console.Out;
		Console.SetOut(output);

		try {
			var parser = new Parser();
			parser.ParseGameFolder("common/governments", modFS, "txt", recursive: false, logFilePaths: true);
		} finally {
			Console.SetOut(originalOut);
		}

		Assert.Contains("Parsing file: TestFiles/CK3/game/common/governments/vanilla_governments.txt", output.ToString());
	}
}