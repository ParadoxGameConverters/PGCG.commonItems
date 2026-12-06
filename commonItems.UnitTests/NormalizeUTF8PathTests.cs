using Xunit;

namespace commonItems.UnitTests; 

public sealed class NormalizeUTF8PathTests {
	[Fact]
	public void NonAllowedCharactersAreReplaced() {
		const string str = @"/\:*?""<>|";
		const string expected = "_________";
		Assert.Equal(expected.Length, str.Length);
		Assert.Equal(expected, CommonFunctions.NormalizeUTF8Path(str));
	}
	[Fact]
	public void AllowedCharactersAreNotReplaced() {
		const string str = "string123";
		Assert.Equal("string123", CommonFunctions.NormalizeUTF8Path(str));
	}
	[Fact]
	public void TabsAreSkipped() {
		const string str = "\tstring123\t";
		Assert.Equal("string123", CommonFunctions.NormalizeUTF8Path(str));
	}
	[Theory]
	[InlineData("Eyalet-i Cezayir-i G\u00E2rb")] // "â" as meant in a Windows-1252 save
	[InlineData("Eyalet-i Cezayir-i G\uFFFDrb")] // ...or what the invalid 0xE2 byte decodes to
	public void NormalizeUTF8PathSurvivesInvalidUTF8Input(string utf8Path) {
		var path = CommonFunctions.NormalizeUTF8Path(utf8Path);

		Assert.StartsWith("Eyalet-i Cezayir-i G", path);
		Assert.EndsWith("rb", path);
	}
}