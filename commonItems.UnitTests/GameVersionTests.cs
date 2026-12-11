using System;
using System.IO;
using Xunit;

namespace commonItems.UnitTests;

public sealed class GameVersionTests {
	private const string TestFilesPath = "TestFiles/";

	[Fact]
	public void GameVersionDefaultsToZeroZeroZeroZero() {
		var version = new GameVersion();
		Assert.Equal("0.0.0.0", version.ToString());
	}
	[Fact]
	public void GameVersionCanBeSetDirectly() {
		var version = new GameVersion(1, 2, 3, 4);
		Assert.Equal("1.2.3.4", version.ToString());
	}
	[Fact]
	public void GameVersionCanBeSetByFourPartString() {
		var version = new GameVersion("1.2.3.4");
		Assert.Equal("1.2.3.4", version.ToString());
	}
	[Fact]
	public void GameVersionCanBeSetByThreePartString() {
		var version = new GameVersion("1.2.3");
		Assert.Equal("1.2.3.0", version.ToString());
	}
	[Fact]
	public void GameVersionCanBeSetByTwoPartString() {
		var version = new GameVersion("1.2");
		Assert.Equal("1.2.0.0", version.ToString());
	}
	[Fact]
	public void GameVersionCanBeSetByOnePartString() {
		var version = new GameVersion("1");
		Assert.Equal("1.0.0.0", version.ToString());
	}
	[Fact]
	public void GameVersionCanBeSetByEmptyString() {
		var version = new GameVersion("");
		Assert.Equal("0.0.0.0", version.ToString());
	}
	[Fact]
	public void GameVersionCanBeSetByStream() {
		const string input = "= {\n"
		                     + "\tfirst = 1\n"
		                     + "\tsecond = 2\n"
		                     + "\tthird = 3\n"
		                     + "\tforth = 4\n" // paradox's misspelling
		                     + "}";
		var reader = new BufferedReader(input);
		var version = new GameVersion(reader);
		Assert.Equal("1.2.3.4", version.ToString());
	}
	[Fact]
	public void EqualityCanBeTrue() {
		var version = new GameVersion(1, 2, 3, 4);
		var version2 = new GameVersion(1, 2, 3, 4);
		Assert.Equal(version, version2);
	}
	[Fact]
	public void InequalityCanBeTrueFromFirstPart() {
		var version = new GameVersion(1, 2, 3, 4);
		var version2 = new GameVersion(2, 2, 3, 4);
		Assert.NotEqual(version, version2);
	}
	[Fact]
	public void InequalityCanBeTrueFromSecondPart() {
		var version = new GameVersion(1, 2, 3, 4);
		var version2 = new GameVersion(1, 3, 3, 4);
		Assert.NotEqual(version, version2);
	}
	[Fact]
	public void InequalityCanBeTrueFromThirdPart() {
		var version = new GameVersion(1, 2, 3, 4);
		var version2 = new GameVersion(1, 2, 4, 4);
		Assert.NotEqual(version, version2);
	}
	[Fact]
	public void InequalityCanBeTrueFromFourthPart() {
		var version = new GameVersion(1, 2, 3, 4);
		var version2 = new GameVersion(1, 2, 3, 5);
		Assert.NotEqual(version, version2);
	}
	[Fact]
	public void GreaterThanCanBeSetFromFourthPart() {
		var version = new GameVersion(1, 2, 3, 5);
		var version2 = new GameVersion(1, 2, 3, 4);
		Assert.True(version > version2);
	}
	[Fact]
	public void GreaterThanCanBeSetFromThirdPart() {
		var version = new GameVersion(1, 2, 4, 3);
		var version2 = new GameVersion(1, 2, 3, 4);
		Assert.True(version > version2);
	}
	[Fact]
	public void GreaterThanCanBeSetFromSecondPart() {
		var version = new GameVersion(1, 3, 2, 3);
		var version2 = new GameVersion(1, 2, 3, 4);
		Assert.True(version > version2);
	}
	[Fact]
	public void GreaterThanCanBeSetFromFirstPart() {
		var version = new GameVersion(2, 1, 2, 3);
		var version2 = new GameVersion(1, 2, 3, 4);
		Assert.True(version > version2);
	}
	[Theory]
	[InlineData("1.0.0.1", "1.0.0.2")]
	[InlineData("1.0.1.0", "1.0.2.0")]
	[InlineData("1.1.0.0", "1.2.0.0")]
	[InlineData("1.0.0.0", "2.0.0.0")]
	public void GreaterThanReturnsFalseForLesser(string lhsVersionString, string rhsVersionString) {
		var lhs = new GameVersion(lhsVersionString);
		var rhs = new GameVersion(rhsVersionString);
		Assert.False(lhs > rhs);
	}

	[Fact]
	public void GreaterThanOrEqualsFromGreaterThan() {
		var version = new GameVersion(2, 1, 2, 3);
		var version2 = new GameVersion(1, 2, 3, 4);
		Assert.True(version >= version2);
	}
	[Fact]
	public void GreaterThanOrEqualsFromEquals() {
		var version = new GameVersion(1, 2, 3, 4);
		var version2 = new GameVersion(1, 2, 3, 4);
		Assert.True(version >= version2);
	}
	[Fact]
	public void LessThanCanBeSetFromFourthPart() {
		var version = new GameVersion(1, 2, 3, 5);
		var version2 = new GameVersion(1, 2, 3, 4);
		Assert.True(version2 < version);
	}
	[Fact]
	public void LessThanCanBeSetFromThirdPart() {
		var version = new GameVersion(1, 2, 4, 3);
		var version2 = new GameVersion(1, 2, 3, 4);
		Assert.True(version2 < version);
	}
	[Fact]
	public void LessThanCanBeSetFromSecondPart() {
		var version = new GameVersion(1, 3, 2, 3);
		var version2 = new GameVersion(1, 2, 3, 4);
		Assert.True(version2 < version);
	}
	[Fact]
	public void LessThanCanBeSetFromFirstPart() {
		var version = new GameVersion(2, 1, 2, 3);
		var version2 = new GameVersion(1, 2, 3, 4);
		Assert.True(version2 < version);
	}
	[Fact]
	public void LessThanOrEqualsFromGreaterThan() {
		var version = new GameVersion(2, 1, 2, 3);
		var version2 = new GameVersion(1, 2, 3, 4);
		Assert.True(version2 <= version);
	}
	[Fact]
	public void LessThanOrEqualsFromEquals() {
		var version = new GameVersion(1, 2, 3, 4);
		var version2 = new GameVersion(1, 2, 3, 4);
		Assert.True(version2 <= version);
	}
	[Fact]
	public void GameVersionEqualMissingFourthPartIsSameAsZero() {
		var version = new GameVersion("1.3.3.0");
		var requiredVersion = new GameVersion("1.3.3");
		Assert.Equal(version, requiredVersion);
	}
	[Fact]
	public void GameVersionNotEqualMissingFourthPartIsNotSameAsThirdPart() {
		var version = new GameVersion("1.3.3.3");
		var requiredVersion = new GameVersion("1.3.3");
		Assert.NotEqual(version, requiredVersion);
	}
	[Fact]
	public void GameVersionFullNameReturned() {
		var version1 = new GameVersion("1.3.0.3");
		var version2 = new GameVersion("1.3.0");
		var version3 = new GameVersion("1.3");
		var version4 = new GameVersion("1");
		var version5 = new GameVersion("");

		Assert.Equal("1.3.0.3", version1.ToString());
		Assert.Equal("1.3.0.0", version2.ToString());
		Assert.Equal("1.3.0.0", version3.ToString());
		Assert.Equal("1.0.0.0", version4.ToString());
		Assert.Equal("0.0.0.0", version5.ToString());
	}
	[Fact]
	public void GameVersionShortNameReturned() {
		var version1 = new GameVersion("1.3.0.3");
		var version2 = new GameVersion("1.3.0");
		var version3 = new GameVersion("1.3");
		var version4 = new GameVersion("1");
		var version5 = new GameVersion("");

		Assert.Equal("1.3.0.3", version1.ToShortString());
		Assert.Equal("1.3.0", version2.ToShortString());
		Assert.Equal("1.3", version3.ToShortString());
		Assert.Equal("1", version4.ToShortString());
		Assert.Equal("", version5.ToShortString());
	}
	[Fact]
	public void GameVersionWildCardReturned() {
		var version1 = new GameVersion("1.3.0.3");
		var version2 = new GameVersion("1.3.0");
		var version3 = new GameVersion("1.3");
		var version4 = new GameVersion("1");
		var version5 = new GameVersion("");

		Assert.Equal("1.3.0.3", version1.ToWildCard());
		Assert.Equal("1.3.0.*", version2.ToWildCard());
		Assert.Equal("1.3.*", version3.ToWildCard());
		Assert.Equal("1.*", version4.ToWildCard());
		Assert.Equal("*", version5.ToWildCard());
	}

	[Fact]
	public void LargerishFalseForLarger() {
		var requiredVersion = new GameVersion("2.1.1.1");
		Assert.False(requiredVersion.IsLargerishThan(new GameVersion("2.1.1.2")));
		Assert.False(requiredVersion.IsLargerishThan(new GameVersion("2.1.2.0")));
		Assert.False(requiredVersion.IsLargerishThan(new GameVersion("2.2.0.0")));
		Assert.False(requiredVersion.IsLargerishThan(new GameVersion("3.0.0.0")));

		Assert.False(requiredVersion.IsLargerishThan(new GameVersion("2.1.2")));
		Assert.False(requiredVersion.IsLargerishThan(new GameVersion("2.2")));
		Assert.False(requiredVersion.IsLargerishThan(new GameVersion("3")));
	}

	[Fact]
	public void LargerishFalseForLargerWithUndefineds() {
		var requiredVersion = new GameVersion("2.1.1");
		Assert.False(requiredVersion.IsLargerishThan(new GameVersion("2.1.2")));
		Assert.False(requiredVersion.IsLargerishThan(new GameVersion("2.1.2.9")));
		Assert.False(requiredVersion.IsLargerishThan(new GameVersion("2.2")));
		Assert.False(requiredVersion.IsLargerishThan(new GameVersion("2.2.2")));
		Assert.False(requiredVersion.IsLargerishThan(new GameVersion("2.2.2.2")));
		Assert.False(requiredVersion.IsLargerishThan(new GameVersion("3")));
	}

	[Fact]
	public void LargerishTrueForSmaller() {
		var requiredVersion = new GameVersion("2.1.1.1");
		Assert.True(requiredVersion.IsLargerishThan(new GameVersion("2.0.0.0")));
		Assert.True(requiredVersion.IsLargerishThan(new GameVersion("2.1.0.0")));
		Assert.True(requiredVersion.IsLargerishThan(new GameVersion("2.1.1.0")));
		Assert.True(requiredVersion.IsLargerishThan(new GameVersion("1.0.0.0")));

		Assert.True(requiredVersion.IsLargerishThan(new GameVersion("2.1.0")));
		Assert.True(requiredVersion.IsLargerishThan(new GameVersion("2.1")));
		Assert.True(requiredVersion.IsLargerishThan(new GameVersion("1")));

		Assert.True(requiredVersion.IsLargerishThan(new GameVersion("1.5")));

		Assert.True(requiredVersion.IsLargerishThan(new GameVersion("0.0.0.0")));
	}

	[Fact]
	public void LargerishTrueForSmallerWithUndefineds() {
		var requiredVersion = new GameVersion("2.1");
		Assert.True(requiredVersion.IsLargerishThan(new GameVersion("2.0")));
		Assert.True(requiredVersion.IsLargerishThan(new GameVersion("2.1")));
		Assert.True(requiredVersion.IsLargerishThan(new GameVersion("2.1.1")));
		Assert.True(requiredVersion.IsLargerishThan(new GameVersion("1")));

		Assert.True(requiredVersion.IsLargerishThan(new GameVersion("2.1.0")));
		Assert.True(requiredVersion.IsLargerishThan(new GameVersion("2.1")));
		Assert.True(requiredVersion.IsLargerishThan(new GameVersion("1")));
		Assert.True(requiredVersion.IsLargerishThan(new GameVersion("1.5")));
		Assert.True(requiredVersion.IsLargerishThan(new GameVersion("1.5.9")));

		Assert.True(requiredVersion.IsLargerishThan(new GameVersion("0.0.0.0")));
	}

	[Fact]
	public void LargerishTrueForOvershootingSmallerish() {
		// This is the main meat.

		var requiredVersion = new GameVersion("2.1");
		Assert.True(requiredVersion.IsLargerishThan(new GameVersion("2.1")));
		Assert.True(requiredVersion.IsLargerishThan(new GameVersion("2.1.99.0")));
		Assert.True(requiredVersion.IsLargerishThan(new GameVersion("2.1.99.99")));
		Assert.True(requiredVersion.IsLargerishThan(new GameVersion("2.1.1.1")));
	}

	[Fact]
	public void LargerishFalseForLargerish() {
		var requiredVersion = new GameVersion("2.1");
		Assert.False(requiredVersion.IsLargerishThan(new GameVersion("2.2")));
		Assert.False(requiredVersion.IsLargerishThan(new GameVersion("3.0")));
	}

	[Fact]
	public void LargerishZeroTrueForZero() {
		var requiredVersion = new GameVersion("0.0.0.0");
		Assert.True(requiredVersion.IsLargerishThan(new GameVersion("0.0.0.0")));
	}

	[Fact]
	public void LargerishForActualIntendedZeroWithSubversions() {
		var requiredVersion = new GameVersion("1.0.9");
		Assert.False(requiredVersion.IsLargerishThan(new GameVersion("1.1")));

		requiredVersion = new GameVersion("1.0.0.9");
		Assert.False(requiredVersion.IsLargerishThan(new GameVersion("1.0.1")));
	}

	[Fact]
	public void LargerishForActualIntendedZeroWithoutSubversions() {
		var requiredVersion = new GameVersion("1.0");
		Assert.False(requiredVersion.IsLargerishThan(new GameVersion("1.1")));

		requiredVersion = new GameVersion("1.0.0");
		Assert.False(requiredVersion.IsLargerishThan(new GameVersion("1.9.1")));
	}

	[Theory]
	[InlineData("1.2.3.*", "1.2.3.*", true)]
	[InlineData("1.2.3.*", "1.2.4", false)]
	[InlineData("1.2.3.*", "1.2.3", true)]
	[InlineData("1.2.3.*", "1.2.2", true)]
	[InlineData("1.2.3.*", "1.3.0", false)]
	[InlineData("1.2.3.*", "1.1.9", true)]
	[InlineData("1.2.3", "1.2.3.*", true)]
	[InlineData("1.2.4", "1.2.3.*", true)]
	[InlineData("1.2.2", "1.2.3.*", false)]
	[InlineData("1.3.0", "1.2.3.*", true)]
	[InlineData("1.1.9", "1.2.3.*", false)]
	[InlineData("1.2.*", "1.2.3", true)]
	[InlineData("1.2.*", "1.3.0", false)]
	[InlineData("1.2.*", "1.2.0", true)]
	[InlineData("1.2.*", "1.1.9", true)]
	[InlineData("1.*", "1.3.4", true)]
	[InlineData("1.*", "2.0.0", false)]
	[InlineData("*", "0.0.0", true)]
	[InlineData("*", "9.9.9", true)]
	[InlineData("1.2.3", "1.2.*", true)]
	[InlineData("1.3.0", "1.2.*", true)]
	[InlineData("1.2.0", "1.2.*", true)]
	[InlineData("1.1.9", "1.2.*", false)]
	[InlineData("1.3.4", "1.*", true)]
	[InlineData("2.0.0", "1.*", true)]
	[InlineData("0.0.0", "*", true)]
	[InlineData("9.9.9", "*", true)]
	// cases found in IRToCK3
	[InlineData("2.0.5", "2.0.4.*", true)]
	[InlineData("2.0.5", "2.0.5.*", true)]
	[InlineData("2.0.5", "2.0.*", true)]
	[InlineData("2.0.5", "2.*", true)]
	public void LargerishWorksCorrectlyForVersionsWithWildcard(string lhs, string rhs, bool expectedResult) {
		var leftVersion = new GameVersion(lhs);
		var rightVersion = new GameVersion(rhs);
		Assert.Equal(expectedResult, leftVersion.IsLargerishThan(rightVersion));
	}

	[Fact]
	public void ExtractVersionFromLauncherExtractsGameVersion() {
		var version = GameVersion.ExtractVersionFromLauncher(Path.Join(TestFilesPath, "launcher-settings.json"));
		Assert.Equal(new GameVersion("1.31.5"), version);
	}

	[Fact]
	public void ExtractVVersionFromLauncherExtractsGameVersion() {
		// They started adding v in front of a version, e.g. EU4 v1.37.0.0
		var version = GameVersion.ExtractVersionFromLauncher(Path.Join(TestFilesPath, "launcher-settings-1.37.json"));
		Assert.Equal(new GameVersion("1.37.0"), version);
	}

	[Fact]
	public void ExtractVersionFromLauncherReturnsNullForMissingFile() {
		var version = GameVersion.ExtractVersionFromLauncher(Path.Join(TestFilesPath, "launcher-settings.json2"));
		Assert.Null(version);
	}

	[Fact]
	public void ExtractVersionFromLauncherReturnsNullForMissingRawVersion() {
		var version = GameVersion.ExtractVersionFromLauncher(Path.Join(TestFilesPath, "ChangeLog.txt"));
		Assert.Null(version);
	}

	[Fact]
	public void ExtractVersionFromLauncherReturnsNullForBrokenRawVersion() {
		var version = GameVersion.ExtractVersionFromLauncher(Path.Join(TestFilesPath, "broken-settings.json"));
		Assert.Null(version);
	}

	[Fact]
	public void ExtractVersionFromLauncherReturnsNullForNonsenseRawVersion() {
		var version = GameVersion.ExtractVersionFromLauncher(Path.Join(TestFilesPath, "broken-settings2.json"));
		Assert.Null(version);
	}

	[Fact]
	public void ExtractVersionFromLauncherReturnsVersionForChangedRawVersion() {
		var version = GameVersion.ExtractVersionFromLauncher(Path.Join(TestFilesPath, "changed-settings.json"));
		Assert.Equal(new GameVersion("1.31.5"), version);
	}

	[Fact]
	public void ExtractVersionFromLauncherReturnsVersionForRome() {
		var version = GameVersion.ExtractVersionFromLauncher(Path.Join(TestFilesPath, "rome-settings.json"));
		Assert.Equal(new GameVersion("2.0.3"), version);
	}

	[Fact]
	public void EqualsObjectWrongTypeIsFalse() {
		var version = new GameVersion(1, 2, 3, 4);
		Assert.False(version.Equals("1.2.3.4"));
		Assert.False(version.Equals((object?)null));
	}

	[Fact]
	public void EqualsObjectSameTypeIsTrue() {
		object version = new GameVersion(1, 2, 3, 4);
		object version2 = new GameVersion(1, 2, 3, 4);
		Assert.True(version.Equals(version2));

		object version3 = new GameVersion(1, 2, 3, 5);
		Assert.False(version.Equals(version3));
	}

	[Fact]
	public void GetHashCodeReflectsParts() {
		var version = new GameVersion(1, 2, 3, 4);
		var version2 = new GameVersion(1, 2, 3, 4);
		Assert.Equal(version.GetHashCode(), version2.GetHashCode());

		var version3 = new GameVersion(1, 2, 3, 5);
		Assert.NotEqual(version.GetHashCode(), version3.GetHashCode());
	}

	[Fact]
	public void EqualityOperatorsReturnCorrectValues() {
		var version = new GameVersion(1, 2, 3, 4);
		Assert.True(version == new GameVersion(1, 2, 3, 4));
		Assert.False(version == new GameVersion(1, 2, 3, 5));
		Assert.False(version != new GameVersion(1, 2, 3, 4));
		Assert.True(version != new GameVersion(1, 2, 3, 5));
	}

	[Fact]
	public void ExtractVersionFromLauncherReturnsNullForUnquotedRawVersion() {
		var version = GameVersion.ExtractVersionFromLauncher(Path.Join(TestFilesPath, "launcher-settings-noquotes.json"));
		Assert.Null(version);
	}

	[Fact]
	public void ExtractVersionFromLauncherReturnsNullForUnterminatedRawVersion() {
		var version = GameVersion.ExtractVersionFromLauncher(Path.Join(TestFilesPath, "launcher-settings-unterminated.json"));
		Assert.Null(version);
	}

	[Fact]
	public void ExtractVersionFromLauncherReturnsZeroForEmptyRawVersion() {
		var version = GameVersion.ExtractVersionFromLauncher(Path.Join(TestFilesPath, "launcher-settings-empty.json"));
		Assert.Equal(new GameVersion(), version);
	}

	[Fact]
	public void ExtractVersionFromLauncherCatchesIOErrors() {
		var method = typeof(GameVersion).GetMethod("ExtractVersionByStringFromLauncher", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
		Assert.NotNull(method);
		var result = method.Invoke(null, new object[] { "rawVersion", Path.Join(TestFilesPath, "launcher-exception-folder") });
		Assert.Null(result);
	}

	[Theory]
	[InlineData("1.2.3.*", "1.2.3.*", true)]
	[InlineData("1.2.3.*", "1.2.4", false)]
	[InlineData("1.2.3.*", "1.2.3", true)]
	[InlineData("1.2.3.*", "1.2.2", false)]
	[InlineData("1.2.3.*", "1.3.0", false)]
	[InlineData("1.2.3.*", "1.1.9", false)]
	[InlineData("1.2.3", "1.2.3.*", true)]
	[InlineData("1.2.4", "1.2.3.*", false)]
	[InlineData("1.2.2", "1.2.3.*", false)]
	[InlineData("1.3.0", "1.2.3.*", false)]
	[InlineData("1.1.9", "1.2.3.*", false)]
	[InlineData("1.2.*", "1.2.3", true)]
	[InlineData("1.2.*", "1.3.0", false)]
	[InlineData("1.2.*", "1.2.0", true)]
	[InlineData("1.2.*", "1.1.9", false)]
	[InlineData("1.*", "1.3.4", true)]
	[InlineData("1.*", "2.0.0", false)]
	[InlineData("*", "0.0.0", true)]
	[InlineData("*", "9.9.9", true)]
	[InlineData("1.2.3", "1.2.*", true)]
	[InlineData("1.3.0", "1.2.*", false)]
	[InlineData("1.2.0", "1.2.*", true)]
	[InlineData("1.1.9", "1.2.*", false)]
	[InlineData("1.3.4", "1.*", true)]
	[InlineData("2.0.0", "1.*", false)]
	[InlineData("0.0.0", "*", true)]
	[InlineData("9.9.9", "*", true)]
	// cases found in IRToCK3
	[InlineData("2.0.4.*", "2.0.5", false)]
	[InlineData("2.0.5.*", "2.0.5", true)]
	[InlineData("2.0.*", "2.0.5", true)]
	[InlineData("2.*", "2.0.5", true)]
	public void IsModCompatibleWithGameReturnsCorrectValue(string modSupportedVersionStr, string installedGameVersionStr, bool expectedResult) {
		var modSupportedVersion = new GameVersion(modSupportedVersionStr);
		var installedGameVersion = new GameVersion(installedGameVersionStr);
		Assert.Equal(expectedResult, GameVersion.IsModCompatibleWithGame(modSupportedVersion, installedGameVersion));
	}

	[Fact]
	public void GameVersionStringSkipsLeadingWhitespaceAndPlusSigns() {
		var version = new GameVersion(" 1.+2. 3.+4");

		Assert.Equal("1.2.3.4", version.ToShortString());
	}

	[Fact]
	public void GameVersionStringAcceptsNegativeParts() {
		var version = new GameVersion("-1.-2");

		Assert.Equal("-1.-2", version.ToShortString());
	}

	[Fact]
	public void GameVersionStringIgnoresPartsAfterFourth() {
		var version = new GameVersion("1.2.3.4.5.6");

		Assert.Equal("1.2.3.4", version.ToShortString());
	}

	[Fact]
	public void GameVersionStringWithTrailingDotThrows() {
		Assert.Throws<FormatException>(() => new GameVersion("1.2."));
	}

	[Fact]
	public void GameVersionStringWithEmptyPartThrows() {
		Assert.Throws<FormatException>(() => new GameVersion("1..3"));
	}

	[Fact]
	public void GameVersionStringWithNonNumericPartThrows() {
		Assert.Throws<FormatException>(() => new GameVersion("1.beta"));
	}

	[Fact]
	public void GameVersionStringWithOverflowingPartThrows() {
		Assert.Throws<OverflowException>(() => new GameVersion("1.99999999999"));
	}

	[Fact]
	public void GameVersionStringAcceptsIntLimits() {
		var version = new GameVersion("2147483647.-2147483648");

		Assert.Equal("2147483647.-2147483648", version.ToShortString());
	}

	[Fact]
	public void ShortNameSkipsMissingParts() {
		var version1 = new GameVersion(1, null, 3, null);
		var version2 = new GameVersion(1, 2, null, 4);
		var version3 = new GameVersion(null, 2, 3, 4);

		Assert.Equal("1.3", version1.ToShortString());
		Assert.Equal("1.2.4", version2.ToShortString());
		Assert.Equal(".2.3.4", version3.ToShortString());
	}

	[Fact]
	public void WildCardStopsAtFirstMissingPart() {
		var version1 = new GameVersion(1, null, 3, null);
		var version2 = new GameVersion(1, 2, null, 4);
		var version3 = new GameVersion(null, 2, 3, 4);
		var version4 = new GameVersion(1, 2, 3, null);

		Assert.Equal("1.*", version1.ToWildCard());
		Assert.Equal("1.2.*", version2.ToWildCard());
		Assert.Equal("*", version3.ToWildCard());
		Assert.Equal("1.2.3.*", version4.ToWildCard());
	}
}