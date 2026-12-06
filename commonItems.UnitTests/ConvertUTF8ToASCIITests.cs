using Xunit;

namespace commonItems.UnitTests;

public sealed class ConvertUTF8ToASCIITests {
	[Theory]
	[InlineData("Eyalet-i Cezayir-i G\u00E2rb")] // "â" as meant in a Windows-1252 save
	[InlineData("Eyalet-i Cezayir-i G\uFFFDrb")] // ...or what the invalid 0xE2 byte decodes to
	public void ConvertUTF8ToASCIISurvivesInvalidUTF8Input(string utf8String) {
		var ascii = EncodingConversions.ConvertUTF8ToASCII(utf8String);

		Assert.StartsWith("Eyalet-i Cezayir-i G", ascii);
		Assert.EndsWith("rb", ascii);
	}
	[Theory]
	[InlineData("Endul\u00C3")] // "Ã" as meant in a Windows-1252 save
	[InlineData("Endul\uFFFD")] // ...or what the truncated 0xC3 byte decodes to
	public void ConvertUTF8ToASCIISurvivesTruncatedUTF8Input(string utf8String) {
		var ascii = EncodingConversions.ConvertUTF8ToASCII(utf8String);

		Assert.StartsWith("Endul", ascii);
	}
	[Fact]
	public void ConvertUTF8ToASCIILeavesPlainASCIIAlone() {
		Assert.Equal("Cezayir-i Garb", EncodingConversions.ConvertUTF8ToASCII("Cezayir-i Garb"));
	}
}