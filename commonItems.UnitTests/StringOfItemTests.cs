using Xunit;

namespace commonItems.UnitTests;

public sealed class StringOfItemTests {
	[Fact]
	public void StringOfItemConvertsBracedObjectsToStrings() {
		const string input =
			"""
			= {
			                \t{
			                \t\tid = 180
			                \t\ttype = 46
			                \t}
			                }
			""";
		var reader = new BufferedReader(input);

		var theItem = reader.GetStringOfItem();
		Assert.Equal(input[2..], theItem.ToString());
	}

	[Fact]
	public void StringOfItemConvertsBracedObjectsToStringsOnExistsEquals() {
		const string input =
			"""
			?= {
			                \t{
			                \t\tid = 180
			                \t\ttype = 46
			                \t}
			                }
			""";
		var reader = new BufferedReader(input);

		var theItem = reader.GetStringOfItem();
		Assert.Equal(input[3..], theItem.ToString()); // without the "?= " at the start
	}

	[Fact]
	public void StringOfItemHandlesQuotedCurlyBracesInString() {
		string input = "= \"blah { blah \"";
		var reader = new BufferedReader(input);
		var stringOfItem = reader.GetStringOfItem();
		Assert.Equal(input[2..], stringOfItem.ToString());

		input = "= \"blah } blah \"";
		reader = new BufferedReader(input);
		stringOfItem = reader.GetStringOfItem();
		Assert.Equal(input[2..], stringOfItem.ToString());
	}

	[Fact]
	public void StringOfItemHandlesNestedQuotedCurlyBraces() {
		string input =
			"""
			= {
				{
					id = "{"
					type = 46
				} bla
			}
			""";
		StringOfItem stringOfItem = new(new BufferedReader(input));
		Assert.Equal(input[2..], stringOfItem.ToString());

		input =
			"""
			= {
				{
					id = "}"
					type = 46
				} bla
			}
			""";
		stringOfItem = new(new BufferedReader(input));
		Assert.Equal(input[2..], stringOfItem.ToString());
	}

	[Fact]
	public void StringOfItemGetsStringAfterEquals() {
		var reader = new BufferedReader(" = foo");
		var theItem = reader.GetStringOfItem();
		Assert.Equal("foo", theItem.ToString());
	}

	[Fact]
	public void StringOfItemKeepsColorsWhole() {
		const string input = "= hsv360 { 40 50 70 }\nnext = item";
		var reader = new BufferedReader(input);

		var theItem = reader.GetStringOfItem();

		Assert.Equal("hsv360 { 40 50 70 }", theItem.ToString());
		Assert.Equal("\nnext = item", reader.ReadToEnd()); // and the stream is right after the color
	}

	[Fact]
	public void StringOfItemKeepsColorsWholeWhenTheBraceIsOnTheNextLine() {
		// Melted saves do this.
		var reader = new BufferedReader("=rgb\n\t\t\t{ 2 4 8 }");

		var theItem = reader.GetStringOfItem();

		Assert.Equal("rgb { 2 4 8 }", theItem.ToString());
	}

	[Fact]
	public void StringOfItemLeavesColorSpaceNamesThatAreJustValues() {
		var reader = new BufferedReader("= rgb\nnext = { item }");

		var theItem = reader.GetStringOfItem();

		Assert.Equal("rgb", theItem.ToString());
	}

	[Fact]
	public void StringOfItemHandlesItemContainingStringWithEscapedQuote() {
		const string input =
			"""
			= {
				foo = "some junk\"}"
				bar = baz
			}
			""";
		var reader = new BufferedReader(input);
		var theItem = reader.GetStringOfItem();
		Assert.Equal(input[2..], theItem.ToString());
	}

	[Fact]
	public void StringOfItemHandlesItemContainingStringWithEscapedBackslash() {
		// Test case for escaped backslash followed by closing quote: "test\\"
		// The backslash is escaped, so the quote should close the string.
		const string input =
			"""
			= {
				foo = "test\\"
				bar = baz
			}
			""";
		var reader = new BufferedReader(input);
		var theItem = reader.GetStringOfItem();
		Assert.Equal(input[2..], theItem.ToString());
	}

	[Fact]
	public void StringOfItemKeepsBlockLongerThanTheReadBuffer() {
		var sb = new System.Text.StringBuilder("{\n");
		for (var i = 0; i < 300; ++i) {
			sb.Append('k').Append(i).Append(" = \"v \\\" } ").Append(i).Append("\" x = { 1 2 } w=\"a\\\\\" Če ").Append('\r').Append('\n');
		}
		sb.Append('}');
		var block = sb.ToString();
		var reader = new BufferedReader("= " + block + " More text");

		Assert.Equal(block, reader.GetStringOfItem().ToString());
		Assert.Equal(" More text", reader.ReadToEnd());
	}

	[Fact]
	public void StringOfItemCanBeConstructedFromString() {
		const string str = "{ key=value }";
		Assert.Equal(str, new StringOfItem(str).ToString());
	}

	[Fact]
	public void StringOfItemKeepsUnclosedContentUpToTheEndOfTheStream() {
		var reader = new BufferedReader("= { abc");
		var theItem = reader.GetStringOfItem();
		Assert.Equal("{ abc", theItem.ToString());

		// An escaped quote doesn't close the string, so the closing brace is never reached either.
		reader = new BufferedReader("= { a = \"b\\\"");
		theItem = reader.GetStringOfItem();
		Assert.Equal("{ a = \"b\\\"", theItem.ToString());
	}

	[Theory]
	[InlineData("string")]
	[InlineData("2")]
	[InlineData("4.56")]
	[InlineData("\"{ quoted object }\"")]
	public void IsArrayOrObjectReturnsFalseForSimpleValues(string str) {
		var stringItem = new StringOfItem(str);
		Assert.False(stringItem.IsArrayOrObject());
	}

	[Theory]
	[InlineData("{ field1=1 field2=2 }")]
	[InlineData("{ 1 2 3 }")]
	[InlineData("rgb { 40 70 50 }")]
	public void IsArrayOrObjectReturnsTrueForArraysAndObjects(string str) {
		var stringItem = new StringOfItem(str);
		Assert.True(stringItem.IsArrayOrObject());
	}
}