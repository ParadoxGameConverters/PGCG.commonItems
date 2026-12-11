using Xunit;

namespace commonItems.UnitTests; 

public sealed class NormalizeStringPathTests {
	[Fact]
	public void NonAllowedCharactersAreReplaced() {
		const string str = @"/\:*?""<>|- ";
		const string expected = "___________";
		Assert.Equal(expected.Length, str.Length);
		Assert.Equal(expected, CommonFunctions.NormalizeStringPath(str));
	}
	[Fact]
	public void AllowedCharactersAreNotReplaced() {
		const string str = "string123";
		Assert.Equal("string123", CommonFunctions.NormalizeStringPath(str));
	}
	[Fact]
	public void SpacesAndDashesAreReplaced() {
		Assert.Equal("my_file_name.dds", CommonFunctions.NormalizeStringPath("my file-name.dds"));
	}
	[Fact]
	public void TabsAreSkipped() {
		const string str = "\tstring123\t";
		Assert.Equal("string123", CommonFunctions.NormalizeStringPath(str));
	}
}