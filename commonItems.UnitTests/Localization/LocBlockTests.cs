using commonItems.Localization;
using System.Collections;
using System.Collections.Generic;
using Xunit;

namespace commonItems.UnitTests.Localization;

public sealed class LocBlockTests {
	[Fact]
	public void LocBlockCanBeModifiedWithOtherLocBlockForEveryLanguage() {
		var nameLocBlock = new LocBlock("key1", "english") {
			["english"] = "$ADJ$ Revolt",
			["french"] = "$ADJ$ révolte",
			["german"] = "$ADJ$ Revolte",
			["russian"] = "$ADJ$ бунт",
			["simp_chinese"] = "$ADJ$ 反叛",
			["spanish"] = "$ADJ$ revuelta",
		};

		var adjLocBlock = new LocBlock("key2", "english") {
			["english"] = "Roman",
			["french"] = "Romain",
			["german"] = "römisch",
			["russian"] = "Роман",
			["simp_chinese"] = "罗马",
			["spanish"] = "Romana",
		};

		nameLocBlock.ModifyForEveryLanguage(adjLocBlock, (baseLoc, modifyingLoc, _) =>
			baseLoc?.Replace("$ADJ$", modifyingLoc, System.StringComparison.Ordinal)
		);
		Assert.Equal("Roman Revolt", nameLocBlock["english"]);
		Assert.Equal("Romain révolte", nameLocBlock["french"]);
		Assert.Equal("römisch Revolte", nameLocBlock["german"]);
		Assert.Equal("Роман бунт", nameLocBlock["russian"]);
		Assert.Equal("罗马 反叛", nameLocBlock["simp_chinese"]);
		Assert.Equal("Romana revuelta", nameLocBlock["spanish"]);
	}

	[Fact]
	public void LocBlockCanBeModifiedWithoutOtherLocBlockForEveryLanguage() {
		var nameLocBlock = new LocBlock("key1", "english") {
			["english"] = "$NUM$ Revolt",
			["french"] = "$NUM$ révolte",
			["german"] = "$NUM$ Revolte",
			["russian"] = "$NUM$ бунт",
			["simp_chinese"] = "$NUM$ 反叛",
			["spanish"] = "$NUM$ revuelta",
		};

		const int number = 2;
		nameLocBlock.ModifyForEveryLanguage((loc, _) => loc?.Replace("$NUM$", number.ToString(), System.StringComparison.Ordinal));
		Assert.Equal("2 Revolt", nameLocBlock["english"]);
		Assert.Equal("2 révolte", nameLocBlock["french"]);
		Assert.Equal("2 Revolte", nameLocBlock["german"]);
		Assert.Equal("2 бунт", nameLocBlock["russian"]);
		Assert.Equal("2 反叛", nameLocBlock["simp_chinese"]);
		Assert.Equal("2 revuelta", nameLocBlock["spanish"]);
	}

	[Fact]
	public void BaseLanguageIsAlwaysIncludedInModifyForEveryLanguageWithOtherBlock() {
		var locBlock = new LocBlock("locBlock", "english") {
			// Base language (English) loc not defined.
			["french"] = "frLocValue",
		};

		var otherLocBlock = new LocBlock("locBlock", "english") {
			["english"] = "enLocValue-2",
			["french"] = "frLocValue-2",
		};

		locBlock.ModifyForEveryLanguage(otherLocBlock, (loc, otherLoc, language) => {
			var baseLocStr = loc ?? "null";
			return $"{baseLocStr} updated with {otherLoc}";
		});
		Assert.Equal("null updated with enLocValue-2", locBlock["english"]);
		Assert.Equal("frLocValue updated with frLocValue-2", locBlock["french"]);
	}

	[Fact]
	public void BaseLanguageIsAlwaysIncludedInModifyForEveryLanguageWithoutOtherBlock() {
		var locBlock = new LocBlock("locBlock", "english") {
			// Base language (English) loc not defined.
			["french"] = "frLocValue",
		};

		locBlock.ModifyForEveryLanguage((loc, language) => string.IsNullOrEmpty(loc) ? $"new loc for language {language}" : $"{loc} updated");
		Assert.Equal("new loc for language english", locBlock["english"]);
		Assert.Equal("frLocValue updated", locBlock["french"]);
	}

	[Fact]
	public void LocBlockCanBeCopyConstructed() {
		var origLocBlock = new LocBlock("key1", "english") {
			["english"] = "a",
			["french"] = "b",
			["german"] = "c",
			["russian"] = "d",
			["simp_chinese"] = "e",
			["spanish"] = "f",
		};

		var copyLocBlock = new LocBlock("key2", origLocBlock);
		Assert.Equal("a", copyLocBlock["english"]);
		Assert.Equal("b", copyLocBlock["french"]);
		Assert.Equal("c", copyLocBlock["german"]);
		Assert.Equal("d", copyLocBlock["russian"]);
		Assert.Equal("e", copyLocBlock["simp_chinese"]);
		Assert.Equal("f", copyLocBlock["spanish"]);
	}

	[Fact]
	public void LocBlockCanCopyFromOtherBlock() {
		var origLocBlock = new LocBlock("key1", "english") {
			["english"] = "a",
			["french"] = "b",
			["german"] = "c",
			["russian"] = "d",
			["simp_chinese"] = "e",
			["spanish"] = "f",
		};

		var copyingLocBlock = new LocBlock("key2", "english");
		copyingLocBlock.CopyFrom(origLocBlock);

		Assert.Equal("a", copyingLocBlock["english"]);
		Assert.Equal("b", copyingLocBlock["french"]);
		Assert.Equal("c", copyingLocBlock["german"]);
		Assert.Equal("d", copyingLocBlock["russian"]);
		Assert.Equal("e", copyingLocBlock["simp_chinese"]);
		Assert.Equal("f", copyingLocBlock["spanish"]);
	}

	[Fact]
	public void LocForNonBaseLanguageDefaultsToBaseLanguageLoc() {
		var locBlock = new LocBlock("key1", "english") {
			["english"] = "Key 1 loc",
		};
		Assert.False(locBlock.HasLocForLanguage("italian"));
		Assert.True(locBlock.HasLocForLanguage("english"));

		Assert.Equal("Key 1 loc", locBlock["italian"]);
	}

	[Fact]
	public void LocForNonBaseLanguageDefaultsToNullIfBaseLanguageHasNoLoc() {
		var locBlock = new LocBlock("key1", "english");
		Assert.False(locBlock.HasLocForLanguage("italian"));
		Assert.False(locBlock.HasLocForLanguage("english"));

		Assert.Null(locBlock["italian"]);
	}

	[Fact]
	public void YmlLocLineIsReturnedInCorrectFormat() {
		var locBlock = new LocBlock("key1", "english") {
			["english"] = "Key 1 loc",
			["french"] = "frLoc",
			["german"] = "",
			["italian"] = null, // will use base language loc
			// korean not defined, will use base language loc
		};

		Assert.Equal(" key1: \"Key 1 loc\"", locBlock.GetYmlLocLineForLanguage("english"));
		Assert.Equal(" key1: \"frLoc\"", locBlock.GetYmlLocLineForLanguage("french"));
		Assert.Equal(" key1: \"\"", locBlock.GetYmlLocLineForLanguage("german"));
		Assert.Equal(" key1: \"Key 1 loc\"", locBlock.GetYmlLocLineForLanguage("italian"));
		Assert.Equal(" key1: \"Key 1 loc\"", locBlock.GetYmlLocLineForLanguage("korean"));
	}

	[Fact]
	public void LocBlockEnumeratesOnlyExplicitlySetLanguages() {
		var locBlock = new LocBlock("key1", "english") {
			["french"] = "frLoc",
			["german"] = null,
		};

		var localizations = new Dictionary<string, string?>();
		foreach (var (language, loc) in locBlock) {
			localizations[language] = loc;
		}

		// The non-generic enumerator exposes the same entries.
		var nonGenericCount = 0;
		foreach (object entry in (IEnumerable)locBlock) {
			++nonGenericCount;
		}

		Assert.Equal(2, localizations.Count);
		Assert.Equal(2, nonGenericCount);
		Assert.Equal("frLoc", localizations["french"]);
		Assert.Null(localizations["german"]);
		// The base language loc is a fallback of the indexer, not an entry of the block.
		Assert.False(localizations.ContainsKey("english"));
	}
}