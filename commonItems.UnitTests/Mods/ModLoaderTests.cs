using commonItems.Exceptions;
using commonItems.Mods;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Threading;
using Xunit;
using ModList = System.Collections.Generic.List<commonItems.Mods.Mod>;

namespace commonItems.UnitTests.Mods;

[Collection("Sequential")]
[CollectionDefinition("Sequential", DisableParallelization = true)]
public sealed class ModLoaderTests {
	private const string TestFilesPath = "TestFiles";
	private static readonly string[] ModDirectories = [
		Path.Combine(TestFilesPath, "mod"),
		Path.Combine(TestFilesPath, "SteamModsFolder", "529340"),
	];
	private readonly GameVersion installedGameVersion = new("1.31");
	private static readonly Lock ConsoleLock = new();

	[Fact]
	public void ModsByPathCanBeLocatedUnpackedAndUpdated() {
		var incomingMods = new ModList {
			new("Some mod", "mod/themod.mod"), // mod's in fact named "The Mod" in the file
		};

		var modLoader = new ModLoader();
		modLoader.LoadMods(TestFilesPath, incomingMods, installedGameVersion, throwForOutOfDateMods: false);
		var mods = modLoader.UsableMods;

		var mod = Assert.Single(mods);
		Assert.Equal(new Mod("The Mod", Path.Combine(TestFilesPath, "mod", "themod")), mod);
		Assert.Collection(mods[0].Dependencies,
			item => Assert.Equal("Packed Mod", item),
			item => Assert.Equal("Missing Mod", item)
		);
	}
	[Fact]
	public void ModsByNameCanBeLocatedUnpackedAndUpdated() {
		var incomingMods = new ModList {
			new("The Mod", string.Empty), // no path given, old-style mod input
		};

		var modLoader = new ModLoader();
		modLoader.LoadMods(TestFilesPath, incomingMods, installedGameVersion, throwForOutOfDateMods: false);
		var mods = modLoader.UsableMods;

		var mod = Assert.Single(mods);
		Assert.Equal(new Mod("The Mod", Path.Combine(TestFilesPath, "mod", "themod")), mod);
		Assert.Collection(mod.Dependencies,
			item => Assert.Equal("Packed Mod", item),
			item => Assert.Equal("Missing Mod", item)
		);
	}
	[Fact]
	public void ModsWithStalePathsCanBeLocatedByName() {
		var incomingMods = new ModList {
			new("The Mod", "mod/renamedthemod.mod"), // mod file no longer has this name
		};

		var modLoader = new ModLoader();
		modLoader.LoadMods(TestFilesPath, incomingMods, installedGameVersion, throwForOutOfDateMods: false);
		var mods = modLoader.UsableMods;

		var mod = Assert.Single(mods);
		Assert.Equal(new Mod("The Mod", Path.Combine(TestFilesPath, "mod", "themod")), mod);
	}
	[Fact]
	public void MetadataModsByFolderPathCanBeLocated() {
		var incomingMods = new ModList {
			new("", "C:/Program Files (x86)/Steam/steamapps/workshop/content/529340/the_metadata_mod_two/"), // saved on another machine
			new("", "D:/Somewhere/Else/mod/the_metadata_mod"),
		};

		var modLoader = new ModLoader();
		modLoader.LoadMods(ModDirectories, incomingMods, installedGameVersion, throwForOutOfDateMods: false);
		var mods = modLoader.UsableMods;

		Assert.Equal(2, mods.Count);
		Assert.Equal(new Mod("The Metadata Mod Two", Path.Combine(TestFilesPath, "SteamModsFolder", "529340", "the_metadata_mod_two")), mods[0]);
		Assert.Equal(new Mod("The Metadata Mod", Path.Combine(TestFilesPath, "mod", "the_metadata_mod")), mods[1]);
		Assert.Equal(new[] { "replaced/path", "replaced/path/two" }, mods[1].ReplacedFolders);
	}
	[Fact]
	public void MetadataModsByNameCanBeLocated() {
		var incomingMods = new ModList {
			new("The Metadata Mod", string.Empty), // no path given, old-style mod input
		};

		var modLoader = new ModLoader();
		modLoader.LoadMods(TestFilesPath, incomingMods, installedGameVersion, throwForOutOfDateMods: false);
		var mods = modLoader.UsableMods;

		var mod = Assert.Single(mods);
		Assert.Equal(new Mod("The Metadata Mod", Path.Combine(TestFilesPath, "mod", "the_metadata_mod")), mod);
	}
	[Fact]
	public void MetadataModsByFolderPathMissingOnDiskAreDiscarded() {
		var incomingMods = new ModList {
			new("", "C:/Program Files (x86)/Steam/steamapps/workshop/content/3450310/3600623918/"),
		};

		var modLoader = new ModLoader();
		modLoader.LoadMods(ModDirectories, incomingMods, installedGameVersion, throwForOutOfDateMods: false);

		Assert.Empty(modLoader.UsableMods);
	}
	[Fact]
	public void MultipleModDirectoriesCanBeLoaded() {
		var incomingMods = new ModList {
			new("The Mod", string.Empty), // no path given, old-style mod input
			new("The Metadata Mod Two", string.Empty),
			new("The Metadata Mod", string.Empty),
			new("Steam Mod", string.Empty), // only present in the second mod directory, as "steam_mod.mod"
		};

		var modLoader = new ModLoader();
		modLoader.LoadMods(ModDirectories, incomingMods, installedGameVersion, throwForOutOfDateMods: false);
		var mods = modLoader.UsableMods;

		Assert.Equal(4, mods.Count);
		Assert.Equal(new Mod("The Mod", Path.Combine(TestFilesPath, "mod", "themod")), mods[0]);
		Assert.Equal(new Mod("The Metadata Mod Two", Path.Combine(TestFilesPath, "SteamModsFolder", "529340", "the_metadata_mod_two")), mods[1]);
		Assert.Equal(new Mod("The Metadata Mod", Path.Combine(TestFilesPath, "mod", "the_metadata_mod")), mods[2]);
		Assert.Equal(new Mod("Steam Mod", Path.Combine(TestFilesPath, "SteamModsFolder", "529340", "steam_mod")), mods[3]);
	}
	[Fact]
	public void NoModDirectoriesAreHandledGracefully() {
		string consoleOutput;
		List<Mod> usableMods;
		lock (ConsoleLock) {
			var output = new StringWriter();
			var originalOut = Console.Out;
			Console.SetOut(output);
			try {
				var modLoader = new ModLoader();
				modLoader.LoadMods([], new ModList { new("The Mod", string.Empty) }, installedGameVersion, throwForOutOfDateMods: false);
				usableMods = modLoader.UsableMods;
				consoleOutput = output.ToString();
			} finally {
				Console.SetOut(originalOut);
			}
		}

		Assert.Empty(usableMods);
		Assert.Contains("[INFO] No mod directories were provided. Skipping mod processing.", consoleOutput);
	}
	[Fact]
	public void BrokenMissingAndNonexistentModsAreDiscarded() {
		var incomingMods = new ModList {
			new("", "mod/themod.mod"), // no name given
			new("Broken mod", "mod/brokenmod.mod"), // no path
			new("Missing mod", "mod/missingmod.mod"), // missing directory
			new("Nonexistent mod", "mod/nonexistentmod.mod"), // doesn't exist.
		};

		var modLoader = new ModLoader();
		modLoader.LoadMods(TestFilesPath, incomingMods, installedGameVersion, throwForOutOfDateMods: false);
		var mods = modLoader.UsableMods;

		var mod = Assert.Single(mods);
		Assert.Equal(new Mod("The Mod", Path.Combine(TestFilesPath, "mod", "themod")), mod);
	}
	[Fact]
	public void CompressedModsCanBeUnpacked() {
		var incomingMods = new ModList {
			new("some packed mod", "mod/packedmod.mod"),
		};

		var modLoader = new ModLoader();
		modLoader.LoadMods(TestFilesPath, incomingMods, installedGameVersion, throwForOutOfDateMods: false);
		var mods = modLoader.UsableMods;

		var mod = Assert.Single(mods);
		Assert.Equal(new Mod("Packed Mod", Path.Combine("mods", "packedmod")), mod);
		Assert.True(Directory.Exists(Path.Combine("mods", "packedmod")));
	}
	[Fact]
	public void BrokenCompressedModsAreSkipped() {
		StringWriter output;
		List<Mod> usableMods;
		lock (ConsoleLock) {
			output = new StringWriter();
			var originalOut = Console.Out;
			Console.SetOut(output);
			try {
				var incomingMods = new ModList {
					new("broken packed mod", "mod/brokenpacked.mod"),
				};

				var modLoader = new ModLoader();
				modLoader.LoadMods(TestFilesPath, incomingMods, installedGameVersion, throwForOutOfDateMods: false);
				usableMods = modLoader.UsableMods;
			} finally {
				Console.SetOut(originalOut);
			}
		}

		Assert.Empty(usableMods);
		Assert.False(Directory.Exists(Path.Combine("mods", "brokenpacked")));
	}

	[Fact]
	public void PartiallyExtractedModsAreCleanedUp() {
		const string uncompressedFolderName = "evilpacked";
		var tempPath = Path.Combine(Path.GetTempPath(), $"commonItems-ModLoaderTests-{Guid.NewGuid()}");
		var modsFolderPath = Path.Combine(tempPath, "mod");
		var zipPath = Path.Combine(modsFolderPath, "evilpacked.zip");
		var uncompressedPath = Path.Combine("mods", uncompressedFolderName);
		try {
			Directory.CreateDirectory(modsFolderPath);
			using (var zipStream = File.Create(zipPath)) {
				using var zipArchive = new ZipArchive(zipStream, ZipArchiveMode.Create);
				var validEntry = zipArchive.CreateEntry("valid.txt");
				using (var writer = new StreamWriter(validEntry.Open())) {
					writer.Write("valid");
				}
				zipArchive.CreateEntry("../escape.txt"); // makes extraction fail halfway through
			}
			File.WriteAllText(Path.Combine(modsFolderPath, "evilpacked.mod"),
				"name=\"Evil Packed Mod\"\n" +
				$"archive=\"{zipPath.Replace('\\', '/')}\"\n");

			var incomingMods = new ModList { new("evil packed mod", "mod/evilpacked.mod") };
			var modLoader = new ModLoader();
			modLoader.LoadMods(tempPath, incomingMods, installedGameVersion, throwForOutOfDateMods: false);

			Assert.Empty(modLoader.UsableMods);
			Assert.False(Directory.Exists(uncompressedPath));
		} finally {
			if (Directory.Exists(tempPath)) {
				Directory.Delete(tempPath, recursive: true);
			}
			if (Directory.Exists(uncompressedPath)) {
				Directory.Delete(uncompressedPath, recursive: true);
			}
		}
	}

	[Fact]
	public void SortModsOrdersModsByDependencies() {
		var modLoader = new ModLoader();
		modLoader.UsableMods.Add(new Mod("Dependent mod", "dependent", ["Base mod"]));
		modLoader.UsableMods.Add(new Mod("Independent mod", "independent"));
		modLoader.UsableMods.Add(new Mod("Base mod", "base"));

		modLoader.SortMods();

		// Matches upstream: mods nothing depends on come first, so dependencies end up last.
		Assert.Collection(modLoader.UsableMods,
			mod => Assert.Equal("Dependent mod", mod.Name),
			mod => Assert.Equal("Independent mod", mod.Name),
			mod => Assert.Equal("Base mod", mod.Name));
	}

	[Fact]
	public void SortModsThrowsForMissingDependencies() {
		var modLoader = new ModLoader();
		modLoader.UsableMods.Add(new Mod("First mod", "first", ["Second mod"]));
		modLoader.UsableMods.Add(new Mod("Second mod", "second", ["First mod"]));

		var exception = Assert.Throws<ArgumentException>(() => modLoader.SortMods());

		Assert.Equal("A mod dependency was missing.", exception.Message);
	}

	[Fact]
	public void LoadModsLogsModDirectoriesAndInvalidMods() {
		string consoleOutput;
		lock (ConsoleLock) {
			var output = new StringWriter();
			var originalOut = Console.Out;
			Console.SetOut(output);
			try {
				var incomingMods = new ModList { new("The Mod", string.Empty) };
				var modLoader = new ModLoader();
				modLoader.LoadMods(TestFilesPath, incomingMods, installedGameVersion, throwForOutOfDateMods: false);
				consoleOutput = output.ToString();
			} finally {
				Console.SetOut(originalOut);
			}
		}

		Assert.Contains("[INFO] \tMods directories are:", consoleOutput);
		Assert.Contains($"\t\t-> [{Path.Combine(TestFilesPath, "mod")}]", consoleOutput);
		Assert.Contains($"[WARN] \t\t\t! Mod at {Path.Combine(TestFilesPath, "mod", "brokenmod.mod")} is invalid.", consoleOutput);
	}

	[Fact]
	public void LoadModsLogsWhenNoMods() {
		string outputStr;
		List<Mod> usableMods;
		lock (ConsoleLock) {
			var output = new StringWriter();
			var originalOut = Console.Out;
			Console.SetOut(output);
			try {
				var modLoader = new ModLoader();
				modLoader.LoadMods(TestFilesPath, [], installedGameVersion, throwForOutOfDateMods: false);
				usableMods = modLoader.UsableMods;
				outputStr = output.ToString();
			} finally {
				Console.SetOut(originalOut);
			}
		}

		Assert.Empty(usableMods);
		Assert.Contains("[INFO] No mods were detected in savegame. Skipping mod processing.", outputStr);
	}

	[Fact]
	public void LoadModsLogsWarningForOutOfDateMods() {
		string consoleOutput;
		List<Mod> usableMods;
		lock (ConsoleLock) {
			var output = new StringWriter();
			var originalOut = Console.Out;
			Console.SetOut(output);
			try {
				var incomingMods = new ModList {
					new("Outdated Mod", "mod/outdated.mod"), // supports up to 1.30
				};
				var modLoader = new ModLoader();
				modLoader.LoadMods(TestFilesPath, incomingMods, installedGameVersion, throwForOutOfDateMods: false);
				usableMods = modLoader.UsableMods;
				consoleOutput = output.ToString();
			} finally {
				Console.SetOut(originalOut);
			}
		}

		// Should still be added to usable mods.
		var mod = Assert.Single(usableMods);
		Assert.Equal(new("Outdated Mod", Path.Combine(TestFilesPath, "mod", "outdated")), mod);
		Assert.Contains("[WARN] \t\tMod [Outdated Mod] supports game version 1.30.*, but your game version is 1.31. " +
		                "Proceeding anyway, but this can cause issues.", consoleOutput);
	}

	[Fact]
	public void LoadModsThrowsForGrosslyOutOfDateModsWhenConfigured() {
		var incomingMods = new ModList {
			new("Outdated Mod", "mod/outdated.mod"), // supports up to 1.30
		};
		var modLoader = new ModLoader();
		var exception = Assert.Throws<UserErrorException>(() =>
			modLoader.LoadMods(TestFilesPath, incomingMods, installedGameVersion, throwForOutOfDateMods: true)
		);

		Assert.Equal("\t\tMod [Outdated Mod] supports game version 1.30.*, but your game version is 1.31. Cannot continue.", exception.Message);
	}

	[Fact]
	public void LoadModsLogWarningForSlightlyOutOfDateMods() {
		string consoleOutput;
		List<Mod> usableMods;
		lock (ConsoleLock) {
			var output = new StringWriter();
			var originalOut = Console.Out;
			Console.SetOut(output);
			try {
				var gameVersion = new GameVersion("1.31.1");

				var incomingMods = new ModList {
					new("Slightly Outdated Mod", "mod/slightlyoutdated.mod"), // supports up to 1.31.0
				};
				var modLoader = new ModLoader();
				modLoader.LoadMods(TestFilesPath, incomingMods, gameVersion, throwForOutOfDateMods: true);
				usableMods = modLoader.UsableMods;
				consoleOutput = output.ToString();
			} finally {
				Console.SetOut(originalOut);
			}
		}
		// Should still be added to usable mods.
		Assert.Single(usableMods);

		// Check if the warning is logged, but should not throw as it's only slightly out of date.
		Assert.Contains("[WARN] \t\tMod [Slightly Outdated Mod] supports game version 1.31.0.*, but your game version is 1.31.1. " +
		                "Proceeding anyway, but this can cause issues.", consoleOutput);
	}

	[Fact]
	public void SteamWorkshopNameCanBeRetrievedForModMissingFromDisk() {
		string consoleOutput;
		List<Mod> usableMods;
		ModList incomingMods;
		lock (ConsoleLock) {
			var output = new StringWriter();
			var originalOut = Console.Out;
			Console.SetOut(output);
			try {
				incomingMods = new ModList {
					new(name: string.Empty, path: "mod/ugc_2845446001.mod"), // Timeline Extension for Invictus
				};
				var modLoader = new ModLoader();
				modLoader.LoadMods(TestFilesPath, incomingMods, installedGameVersion, throwForOutOfDateMods: false);
				usableMods = modLoader.UsableMods;
				consoleOutput = output.ToString();
			} finally {
				Console.SetOut(originalOut);
			}
		}

		Assert.Empty(usableMods);
		// Check generic part is always present; workshop name part may vary or be missing if Steam request fails (network flakiness)
		Assert.Contains($"Savegame uses mod at {incomingMods[0].Path}", consoleOutput);
		Assert.Contains("which is not present on disk.", consoleOutput);
	}

	[Fact]
	public void NamedModWithoutPathIsReportedAsMissing() {
		string consoleOutput;
		List<Mod> usableMods;
		lock (ConsoleLock) {
			var output = new StringWriter();
			var originalOut = Console.Out;
			Console.SetOut(output);
			try {
				// The name is not on disk and no path is given, as in old-style savegames.
				var modLoader = new ModLoader();
				modLoader.LoadMods(TestFilesPath, new ModList { new("Absent Mod", string.Empty) }, installedGameVersion, throwForOutOfDateMods: false);
				usableMods = modLoader.UsableMods;
				consoleOutput = output.ToString();
			} finally {
				Console.SetOut(originalOut);
			}
		}

		Assert.Empty(usableMods);
		Assert.Contains("[WARN] \t\tSavegame uses mod [Absent Mod], which is not present on disk.", consoleOutput);
	}

	[Fact]
	public void ModsWithPathToNonModFileAreLocatedByName() {
		var incomingMods = new ModList {
			new("The Mod", "mod/not_a_mod_file.txt"), // path from the savegame is stale, so the cached name is used
		};

		var modLoader = new ModLoader();
		modLoader.LoadMods(TestFilesPath, incomingMods, installedGameVersion, throwForOutOfDateMods: false);

		var mod = Assert.Single(modLoader.UsableMods);
		Assert.Equal(new Mod("The Mod", Path.Combine(TestFilesPath, "mod", "themod")), mod);
	}

	[Fact]
	public void MissingModsDirectoryThrows() {
		var modLoader = new ModLoader();

		var exception = Assert.Throws<DirectoryNotFoundException>(() => modLoader.LoadMods(
			"TestFiles/missing_mods_directory", new ModList { new("The Mod", string.Empty) }, installedGameVersion, throwForOutOfDateMods: false));

		Assert.StartsWith("Mods directory path is invalid! Is it at: ", exception.Message);
	}

	[Fact]
	public void UnparsableModFilesAreSkippedWithAWarning() {
		var tempPath = Path.Combine(Path.GetTempPath(), $"commonItems-ModLoaderTests-{Guid.NewGuid()}");
		string consoleOutput;
		List<Mod> usableMods;
		lock (ConsoleLock) {
			var output = new StringWriter();
			var originalOut = Console.Out;
			Console.SetOut(output);
			try {
				var modsFolderPath = Path.Combine(tempPath, "mod");
				Directory.CreateDirectory(modsFolderPath);
				// A supported_version that isn't a version makes the mod parser throw.
				File.WriteAllText(Path.Combine(modsFolderPath, "broken_version.mod"),
					"name=\"Broken Version\"\npath=\"mod/broken_version\"\nsupported_version=\"not a version\"\n");

				var modLoader = new ModLoader();
				modLoader.LoadMods(tempPath, new ModList { new(string.Empty, "mod/broken_version.mod") }, installedGameVersion, throwForOutOfDateMods: false);
				usableMods = modLoader.UsableMods;
				consoleOutput = output.ToString();
			} finally {
				Console.SetOut(originalOut);
				Directory.Delete(tempPath, recursive: true);
			}
		}

		Assert.Empty(usableMods);
		Assert.Contains("Error while caching", consoleOutput);
		Assert.Contains("Error while reading", consoleOutput);
	}

	[Fact]
	public void UnparsableMetadataModsAreSkippedWithAWarning() {
		var tempPath = Path.Combine(Path.GetTempPath(), $"commonItems-ModLoaderTests-{Guid.NewGuid()}");
		string consoleOutput;
		List<Mod> usableMods;
		lock (ConsoleLock) {
			var output = new StringWriter();
			var originalOut = Console.Out;
			Console.SetOut(output);
			try {
				var metadataFolder = Path.Combine(tempPath, "mod", "broken_metadata", ".metadata");
				Directory.CreateDirectory(metadataFolder);
				File.WriteAllText(Path.Combine(metadataFolder, "metadata.json"), "this is not json");

				var modLoader = new ModLoader();
				modLoader.LoadMods(tempPath, new ModList { new(string.Empty, "mod/broken_metadata") }, installedGameVersion, throwForOutOfDateMods: false);
				usableMods = modLoader.UsableMods;
				consoleOutput = output.ToString();
			} finally {
				Console.SetOut(originalOut);
				Directory.Delete(tempPath, recursive: true);
			}
		}

		Assert.Empty(usableMods);
		Assert.Contains("Error while caching", consoleOutput);
		Assert.Contains("Error while reading", consoleOutput);
	}

	[Fact]
	public void MetadataModsWithoutANameAreSkippedWithAWarning() {
		var tempPath = Path.Combine(Path.GetTempPath(), $"commonItems-ModLoaderTests-{Guid.NewGuid()}");
		string consoleOutput;
		List<Mod> usableMods;
		lock (ConsoleLock) {
			var output = new StringWriter();
			var originalOut = Console.Out;
			Console.SetOut(output);
			try {
				var metadataFolder = Path.Combine(tempPath, "mod", "nameless_metadata", ".metadata");
				Directory.CreateDirectory(metadataFolder);
				File.WriteAllText(Path.Combine(metadataFolder, "metadata.json"), """{ "game_custom_data": {} }""");

				var modLoader = new ModLoader();
				modLoader.LoadMods(tempPath, new ModList { new(string.Empty, "mod/nameless_metadata") }, installedGameVersion, throwForOutOfDateMods: false);
				usableMods = modLoader.UsableMods;
				consoleOutput = output.ToString();
			} finally {
				Console.SetOut(originalOut);
				Directory.Delete(tempPath, recursive: true);
			}
		}

		Assert.Empty(usableMods);
		Assert.Contains("has invalid metadata.", consoleOutput);
	}

	[Fact]
	public void ModPointingToAMissingFolderIsReportedWithoutName() {
		string consoleOutput;
		List<Mod> usableMods;
		lock (ConsoleLock) {
			var output = new StringWriter();
			var originalOut = Console.Out;
			Console.SetOut(output);
			try {
				// The mod file exists but the folder it points to doesn't.
				var modLoader = new ModLoader();
				modLoader.LoadMods(TestFilesPath, new ModList { new(string.Empty, "mod/missingmod.mod") }, installedGameVersion, throwForOutOfDateMods: false);
				usableMods = modLoader.UsableMods;
				consoleOutput = output.ToString();
			} finally {
				Console.SetOut(originalOut);
			}
		}

		Assert.Empty(usableMods);
		Assert.Contains("[WARN] \t\tMod at mod/missingmod.mod points to mod/missingmod which does not exist! " +
		                "Skipping at your risk, but this can greatly affect conversion.", consoleOutput);
	}

	[Fact]
	public void CompressedModsAreSearchedUntilOneMatches() {
		var originalDirectory = Environment.CurrentDirectory;
		var tempPath = Path.Combine(Path.GetTempPath(), $"commonItems-ModLoaderTests-{Guid.NewGuid()}");
		Directory.CreateDirectory(tempPath);
		List<Mod> usableMods;
		bool packedModExtracted;
		bool brokenModExtracted;
		try {
			// Extraction goes to the working directory, so keep it out of the checkout.
			Environment.CurrentDirectory = tempPath;
			var incomingMods = new ModList {
				new("Packed Mod", "mod/packedmod.mod"),
				new("Broken Packed Mod", "mod/brokenpacked.mod"),
			};

			var modLoader = new ModLoader();
			modLoader.LoadMods(Path.Combine(originalDirectory, TestFilesPath), incomingMods, installedGameVersion, throwForOutOfDateMods: false);
			usableMods = modLoader.UsableMods;
			packedModExtracted = Directory.Exists(Path.Combine(tempPath, "mods", "packedmod"));
			brokenModExtracted = Directory.Exists(Path.Combine(tempPath, "mods", "brokenpacked"));
		} finally {
			Environment.CurrentDirectory = originalDirectory;
			Directory.Delete(tempPath, recursive: true);
		}

		// The working one is extracted, the broken one is skipped.
		var mod = Assert.Single(usableMods);
		Assert.Equal("Packed Mod", mod.Name);
		Assert.Equal(Path.Combine("mods", "packedmod"), mod.Path);
		Assert.True(packedModExtracted);
		Assert.False(brokenModExtracted);
	}
}