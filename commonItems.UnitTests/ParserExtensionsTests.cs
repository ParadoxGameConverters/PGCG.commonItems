using AwesomeAssertions;
using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace commonItems.UnitTests;

[Collection("Sequential")]
public sealed class ParserExtensionsTests {
	[Fact]
	public void UnregisteredItemsCanBeStoredInASet() {
		var reader = new BufferedReader("""
		                                			a={}
		                                			1 = {}
		                                			ignore_me_1={}
		                                			ignore_me_2 = {}
		                                """);
		var ignoredTokens = new HashSet<string>();

		Assert.Empty(ignoredTokens);

		var parser = new Parser();
		parser.RegisterKeyword("a", ParserHelpers.IgnoreItem);
		parser.RegisterRegex(CommonRegexes.Integer, ParserHelpers.IgnoreItem);
		parser.IgnoreAndStoreUnregisteredItems(ignoredTokens);

		parser.ParseStream(reader);
		ignoredTokens.Should().BeEquivalentTo("ignore_me_1", "ignore_me_2");
	}

	[Fact]
	public void IgnoreAndStoreUnregisteredItemsIgnoresUnregisteredItemsOnExistsEquals() {
		var reader = new BufferedReader("""
		                                			a?={}
		                                			1 ?= {}
		                                			ignore_me_1?={}
		                                			ignore_me_2 ?= {}
		                                """);
		var ignoredTokens = new HashSet<string>();

		Assert.Empty(ignoredTokens);

		var parser = new Parser();
		parser.RegisterKeyword("a", ParserHelpers.IgnoreItem);
		parser.RegisterRegex(CommonRegexes.Integer, ParserHelpers.IgnoreItem);
		parser.IgnoreAndStoreUnregisteredItems(ignoredTokens);

		parser.ParseStream(reader);
		ignoredTokens.Should().BeEquivalentTo("ignore_me_1", "ignore_me_2");
	}

	[Fact]
	public void UnregisteredItemsAreIgnoredSilently() {
		var output = new StringWriter();
		var originalOut = Console.Out;
		Console.SetOut(output);

		try {
			var parser = new Parser();
			parser.IgnoreUnregisteredItems();
			parser.ParseStream(new BufferedReader("ignore_me = { a = b } 1 = {}"));
		} finally {
			Console.SetOut(originalOut);
		}

		Assert.DoesNotContain("Ignoring keyword", output.ToString());
	}
}