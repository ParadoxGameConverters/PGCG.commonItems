using commonItems.Localization;
using commonItems.Mods;
using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace commonItems.UnitTests.Localization;

[Collection("Sequential")]
[CollectionDefinition("Sequential", DisableParallelization = true)]
public sealed class LocDBTests {
	[Fact]
	public void LocalizationCanBeLoadedAndMatched() {
		var reader1 = new BufferedReader(
			"l_english:\n" +
			" key1:0 \"value 1\" # comment\n" +
			" key2:0 \"value \"subquoted\" 2\"\n"
		);
		var reader2 = new BufferedReader(
			"l_french:\n" +
			" key1:0 \"valuee 1\"\n" +
			" key2:0 \"valuee \"subquoted\" 2\"\n"
		);
		var reader3 = new BufferedReader(
			"l_english:\n" +
			" key1:0 \"replaced value 1\"\n"
		);

		var locDB = new LocDB("english", "french");
		locDB.ScrapeStream(reader1);
		locDB.ScrapeStream(reader2);
		locDB.ScrapeStream(reader3);

		Assert.Equal("replaced value 1", locDB.GetLocBlockForKey("key1")!["english"]);
		Assert.Equal("value \"subquoted\" 2", locDB.GetLocBlockForKey("key2")!["english"]);
		Assert.Equal("valuee 1", locDB.GetLocBlockForKey("key1")!["french"]);
		Assert.Equal("valuee \"subquoted\" 2", locDB.GetLocBlockForKey("key2")!["french"]);
	}

	[Fact]
	private void LocalizationWithNonStandardIndentIsCorrectlyRead() {
		var noIndentReader = new BufferedReader(
			"l_english:\n" +
			"key1:0 \"value 1\" # comment\n" +
			"key2:0 \"value \"subquoted\" 2\"\n"
		);
		var locDB = new LocDB("english");
		locDB.ScrapeStream(noIndentReader);
		Assert.Equal("value 1", locDB.GetLocBlockForKey("key1")!["english"]);
		Assert.Equal("value \"subquoted\" 2", locDB.GetLocBlockForKey("key2")!["english"]);

		var bigIndentReader = new BufferedReader(
			"l_english:\n" +
			"    key1:0 \"value 1\" # comment\n" +
			"    key2:0 \"value \"subquoted\" 2\"\n"
		);
		locDB = new LocDB("english");
		locDB.ScrapeStream(bigIndentReader);
		Assert.Equal("value 1", locDB.GetLocBlockForKey("key1")!["english"]);
		Assert.Equal("value \"subquoted\" 2", locDB.GetLocBlockForKey("key2")!["english"]);
	}

	[Fact]
	public void UnquotedLocIsIgnored() {
		var reader = new BufferedReader(
			"l_english:\n" +
			" key1:0 unquotedValue"
		);
		var locDB = new LocDB("english");
		locDB.ScrapeStream(reader);
		Assert.Null(locDB.GetLocBlockForKey("key1"));
	}

	[Fact]
	public void LocUnseparatedFromKeyIsIgnored() {
		var reader = new BufferedReader(
			"l_english:\n" +
			" key1 \"loc\""
		);
		var locDB = new LocDB("english");
		locDB.ScrapeStream(reader);
		Assert.Null(locDB.GetLocBlockForKey("key1"));
	}

	[Fact]
	public void CommentLinesAreIgnored() {
		var reader = new BufferedReader(
			"l_english:\n" +
			"#key1: \"loc\""
		);
		var locDB = new LocDB("english");
		locDB.ScrapeStream(reader);
		Assert.Null(locDB.GetLocBlockForKey("key1"));
	}

	[Fact]
	public void LocDBReturnsNullForMissingKey() {
		var locDB = new LocDB("english");
		Assert.Null(locDB.GetLocBlockForKey("key1"));
	}

	[Fact]
	public void LocDBReturnsEnglishForMissingLanguage() {
		var locDB = new LocDB("english", "french");
		var reader = new BufferedReader(
			"l_english:\n" +
			" key1:1 \"value 1\" # comment\n"
		);
		locDB.ScrapeStream(reader);

		Assert.Equal("value 1", locDB.GetLocBlockForKey("key1")!["french"]);
	}

	[Fact]
	public void LocalizationCanBeAddedForKey() {
		var locDB = new LocDB("english", "french", "german", "russian", "simp_chinese", "spanish");
		Assert.Null(locDB.GetLocBlockForKey("key1"));
		var newLocBlock = locDB.AddLocBlock("key1");
		newLocBlock["english"] = "Roman";
		newLocBlock["french"] = "Romain";

		var locBlock = locDB.GetLocBlockForKey("key1");
		Assert.NotNull(locBlock);
		Assert.Equal("Roman", locBlock["english"]);
		Assert.Equal("Romain", locBlock["french"]);
	}

	[Fact]
	public void LocLanguageCanBeInferredFromFileName() {
		var locDB = new LocDB("english", "french");
		locDB.ScrapeFile("TestFiles/Localization/test_file_without_language_key_l_french.yml"); // File is missing the language key inside.
		Assert.Equal("Test loc 1", locDB.GetLocBlockForKey("test_key_1")!["french"]);
		Assert.Equal("Test loc 2", locDB.GetLocBlockForKey("test_key_2")!["french"]);
	}

	[Fact]
	public void LocLanguageIsNotInferredFromFileNameIfItDoesNotContainTheLanguageName() {
		var locDB = new LocDB("english", "french");
		locDB.ScrapeFile("TestFiles/Localization/test_file_without_language_key.yml"); // File is missing the language key inside.
		Assert.Null(locDB.GetLocBlockForKey("test_key_1"));
		Assert.Null(locDB.GetLocBlockForKey("test_key_2"));
	}

	[Fact]
	public void UnsupportedLanguageDoesNotCauseWarningsAboutUnspecifiedLanguage() {
		var output = new StringWriter();
		Console.SetOut(output);

		var locDB = new LocDB("english", "french");
		var reader = new BufferedReader(
			"l_korean:\n" +
			" key1:1 \"value 1\" # comment\n"
		);
		locDB.ScrapeStream(reader);

		Assert.DoesNotContain("without language specified!", output.ToString());
		Assert.Null(locDB.GetLocBlockForKey("key1"));
	}

	[Fact]
	public void VanillaAndModLocIsScraped() {
		var output = new StringWriter();
		Console.SetOut(output);

		var locDB = new LocDB("english", "french", "spanish");
		var mods = new List<Mod> { new("themod", "TestFiles/mod/themod") };
		var modFS = new ModFilesystem("TestFiles/CK3/game", mods);
		locDB.ScrapeLocalizations(modFS);

		Assert.Equal("value1 modded", locDB.GetLocBlockForKey("KEY1")!["english"]);
		Assert.Equal("valeur1", locDB.GetLocBlockForKey("KEY1")!["french"]);
		Assert.Equal("value2", locDB.GetLocBlockForKey("KEY2")!["english"]);
		Assert.Equal("valeur2", locDB.GetLocBlockForKey("KEY2")!["french"]);
		Assert.Equal("mod loc", locDB.GetLocBlockForKey("MOD_KEY1")!["english"]);

		Assert.Contains("Scraping loc line [ NO_LANGUAGE_KEY1:0 \"loc w/o language\"] without language specified!", output.ToString());
		Assert.Equal("valor", locDB.GetLocBlockForKey("KEY1")!["spanish"]);
	}

	[Fact]
	public void ScrapedLocFilesCanMixLineEndingsAndLanguages() {
		var gamePath = Path.Combine(Path.GetTempPath(), $"commonItems-LocDBTests-{Guid.NewGuid()}");
		var locPath = Path.Combine(gamePath, "localization");
		Directory.CreateDirectory(locPath);
		try {
			const string text =
				"l_korean:\n key0:0 \"korean\"\r\n" +
				"l_english:\r\n key1:0 \"one\"\r key2:0 \"two\"   \n\n    \n" +
				"l_korean:\n key4:0 \"korean again\"\r\n" +
				"l_french:\r key1:0 \"un\"\r\n key3:0 \"trois\"";
			File.WriteAllText(Path.Combine(locPath, "mixed.yml"), text, new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

			var locDB = new LocDB("english", "french");
			locDB.ScrapeLocalizations(new ModFilesystem(gamePath, new List<Mod>()));
			var streamLocDB = new LocDB("english", "french");
			Assert.Equal(4, streamLocDB.ScrapeStream(new BufferedReader(text)));

			foreach (var db in new[] { locDB, streamLocDB }) {
				Assert.Null(db.GetLocBlockForKey("key0"));
				Assert.Equal("one", db.GetLocBlockForKey("key1")!["english"]);
				Assert.Equal("un", db.GetLocBlockForKey("key1")!["french"]);
				Assert.Equal("two", db.GetLocBlockForKey("key2")!["english"]);
				Assert.Equal("trois", db.GetLocBlockForKey("key3")!["french"]);
				Assert.Null(db.GetLocBlockForKey("key4"));
			}
		} finally {
			Directory.Delete(gamePath, recursive: true);
		}
	}

	[Fact]
	public void NonYmlFilesAreNotScrapedForLocalization() {
		var locDB = new LocDB("english", "french", "spanish");
		var modFS = new ModFilesystem("TestFiles/CK3/game", new List<Mod>());
		locDB.ScrapeLocalizations(modFS);

		Assert.Null(locDB.GetLocBlockForKey("NON_LOC_KEY"));
	}

	[Fact]
	public void LocalizationIsCorrectlyReadFromUTF8Files() {
		var locDB = new LocDB("english", "french");
		locDB.ScrapeFile("TestFiles/Localization/test_l_french_without_bom.yml");

		Assert.Equal("Test loc 1", locDB.GetLocBlockForKey("test_key_1")!["french"]);
		Assert.Equal("Test loc 2", locDB.GetLocBlockForKey("test_key_2")!["french"]);
	}
	[Fact]
	public void LocalizationIsCorrectlyReadFromUTF8BOMFiles() {
		var locDB = new LocDB("english", "french");
		locDB.ScrapeFile("TestFiles/Localization/test_l_french_with_bom.yml");

		Assert.Equal("Test loc 1", locDB.GetLocBlockForKey("test_key_1")!["french"]);
		Assert.Equal("Test loc 2", locDB.GetLocBlockForKey("test_key_2")!["french"]);
	}

	[Fact]
	public void AddLocForKeyAndLanguageCanCreateOrUpdateLocBlock() {
		var locDB = new LocDB("english", "french");

		const string testLocKey = "testLocKey";
		Assert.Null(locDB.GetLocBlockForKey(testLocKey));

		locDB.AddLocForKeyAndLanguage(testLocKey, "french", loc: "Romain");
		Assert.Null(locDB.GetLocBlockForKey(testLocKey)!["english"]);
		Assert.Equal("Romain", locDB.GetLocBlockForKey(testLocKey)!["french"]);

		locDB.AddLocForKeyAndLanguage(testLocKey, "english", loc: "Roman");
		Assert.Equal("Roman", locDB.GetLocBlockForKey(testLocKey)!["english"]);
		Assert.Equal("Romain", locDB.GetLocBlockForKey(testLocKey)!["french"]);
	}

	[Fact]
	public void UnsupportedLanguageHeaderClearsCurrentLanguage() {
		var output = new StringWriter();
		Console.SetOut(output);

		var locDB = new LocDB("base_language", "second_language");
		var reader = new BufferedReader(
			"l_base_language:\n" +
			" KEY:0 \"base_value\"\n" +
			"l_third_language:\n" +
			" KEY_TWO:0 \"unsupported_value\""
		);

		var lines = locDB.ScrapeStream(reader);

		Assert.Equal(1, lines);
		Assert.Null(locDB.GetLocBlockForKey("KEY_TWO"));
		// Unlike the C++ version, lines of languages that aren't read are skipped without a warning.
		Assert.DoesNotContain("without language specified!", output.ToString());
	}

	[Fact]
	public void KeysStartingWithLanguagePrefixAreNotLanguageHeaders() {
		var locDB = new LocDB("base_language", "second_language");
		var reader = new BufferedReader(
			"l_base_language:\n" +
			" l_german:1 \"Deutsch\"\n" +
			" l_some_lake:0 \"Some Lake\"\n" +
			" KEY:0 \"base_value\"\n"
		);

		var lines = locDB.ScrapeStream(reader);

		Assert.Equal(3, lines);
		Assert.Equal("Deutsch", locDB.GetLocBlockForKey("l_german")!["base_language"]);
		Assert.Equal("Some Lake", locDB.GetLocBlockForKey("l_some_lake")!["base_language"]);
		Assert.Equal("base_value", locDB.GetLocBlockForKey("KEY")!["base_language"]);
	}

	[Fact]
	public void LanguageHeaderCanBeFollowedByComment() {
		var locDB = new LocDB("base_language", "second_language");
		var reader = new BufferedReader(
			"l_second_language: # some comment\n" +
			" KEY:0 \"second_value\"\n"
		);

		var lines = locDB.ScrapeStream(reader);

		Assert.Equal(1, lines);
		Assert.Equal("second_value", locDB.GetLocBlockForKey("KEY")!["second_language"]);
	}

	[Fact]
	public void ScrapeLocalizationsWithNoLocalizationFilesReadsNothing() {
		var output = new StringWriter();
		var originalOut = Console.Out;
		Console.SetOut(output);

		var gamePath = Path.Combine(Path.GetTempPath(), $"commonItems-LocDBTests-{Guid.NewGuid()}");
		Directory.CreateDirectory(gamePath);
		try {
			var locDB = new LocDB("english", "french");
			locDB.ScrapeLocalizations(new ModFilesystem(gamePath, new List<Mod>()));

			Assert.Null(locDB.GetLocBlockForKey("KEY"));
		} finally {
			Console.SetOut(originalOut);
			Directory.Delete(gamePath, recursive: true);
		}

		Assert.Contains("[INFO] 0 localization lines read.", output.ToString());
	}

	[Fact]
	public void ScrapeFileReturnsZeroAndLogsWarningWhenFileCannotBeOpened() {
		var output = new StringWriter();
		var originalOut = Console.Out;
		Console.SetOut(output);

		const string filePath = "TestFiles/Localization/missing_file_l_english.yml";
		var locDB = new LocDB("english", "french");
		int linesRead;
		try {
			linesRead = locDB.ScrapeFile(filePath);
		} finally {
			Console.SetOut(originalOut);
		}

		Assert.Equal(0, linesRead);
		Assert.Contains($"[WARN] Could not parse localization file {filePath}: ", output.ToString());
	}
}