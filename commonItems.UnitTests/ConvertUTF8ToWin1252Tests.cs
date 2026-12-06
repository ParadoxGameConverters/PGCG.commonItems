using Xunit;

namespace commonItems.UnitTests;

public sealed class ConvertUTF8ToWin1252Tests {
	[Theory]
	[InlineData("Eyalet-i Cezayir-i G\u00E2rb")] // "â" as meant in a Windows-1252 save
	[InlineData("Eyalet-i Cezayir-i G\uFFFDrb")] // ...or what the invalid 0xE2 byte decodes to
	public void ConvertUTF8ToWin1252SurvivesInvalidUTF8Input(string utf8String) {
		var win1252 = EncodingConversions.ConvertUTF8ToWin1252(utf8String);

		Assert.StartsWith("Eyalet-i Cezayir-i G", win1252);
		Assert.EndsWith("rb", win1252);
	}
	[Fact]
	public void ConvertUTF8ToWin1252KeepsCharactersSpecificToWindows1252() {
		Assert.Equal("\u20AC\u0152", EncodingConversions.ConvertUTF8ToWin1252("\u20AC\u0152"));
	}
}