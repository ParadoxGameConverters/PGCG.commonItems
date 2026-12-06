using commonItems.Exceptions;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;

namespace commonItems.Mods; 

public sealed partial class ModLoader {
	private readonly List<Mod> possibleUncompressedMods = []; // name, absolute path to mod directory
	private readonly List<Mod> possibleCompressedMods = []; // name, absolute path to zip file
	private readonly Dictionary<string, string> modCache = []; // name, mod file or mod folder name within a mods directory
	public List<Mod> UsableMods { get; } = []; // name, absolute path for directories, relative for unpacked

	public void LoadMods(string gameDocumentsPath, List<Mod> incomingMods, GameVersion gameVersion, bool throwForOutOfDateMods) {
		LoadMods([Path.Combine(gameDocumentsPath, "mod")], incomingMods, gameVersion, throwForOutOfDateMods);
	}

	public void LoadMods(IReadOnlyList<string> gameModPaths, List<Mod> incomingMods, GameVersion gameVersion, bool throwForOutOfDateMods) {
		if (gameModPaths.Count == 0) {
			Logger.Info("No mod directories were provided. Skipping mod processing.");
			return;
		}

		if (incomingMods.Count == 0) {
			// We shouldn't even be here if the save didn't have mods! Why were Mods called?
			Logger.Info("No mods were detected in savegame. Skipping mod processing.");
			return;
		}

		// First see what we're up against. Cache the mod names, as old-style savegames only provide names and no paths.
		modCache.Clear();
		Logger.Info("\tMods directories are:");
		foreach (var gameModPath in gameModPaths) {
			Logger.Info($"\t\t-> [{gameModPath}]");
			CacheModNames(gameModPath);
		}

		// We enter this function with a List of (optional) mod names and (required) mod file locations from the savegame.
		// We need to read all the mod files, check their paths (and potential archives for ancient mods) unpack what's
		// necessary, and exit with a vector of updated mod names (savegame can differ from actual mod file) and mod folder
		// locations.

		// The function below reads all the incoming .mod files and verifies their internal paths/archives are correct and
		// point to something present on disk. No unpacking yet.
		Logger.Info("\tLoading Mod Directories.");
		LoadModDirectories(gameModPaths, incomingMods);

		// Now we merge all detected .mod files together.
		Logger.Info("\tDetermining mod usability");
		var allMods = new List<Mod>();
		allMods.AddRange(possibleUncompressedMods);
		allMods.AddRange(possibleCompressedMods);

		// With a list of all detected and matched mods, we unpack the compressed ones (if any) and store the results.
		foreach (var mod in allMods) {
			// This invocation will unpack any compressed mods into our converter's folder, and skip already unpacked ones.
			var possibleModPath = UncompressAndReturnNewPath(mod.Name);
			if (possibleModPath == null) {
				Logger.Warn($"\t\tFailure unpacking {mod.Name}, skipping this mod at your risk.");
				continue;
			}

			if (mod.SupportedGameVersion.HasValue) {
				var supported = mod.SupportedGameVersion.Value;
				var isSlightlyOutOfDate = IsSlightlyOutOfDateModVersion(supported, gameVersion);
				var isIncompatible = !GameVersion.IsModCompatibleWithGame(supported, gameVersion);
				if (isIncompatible || isSlightlyOutOfDate) {
					string problemStr = $"\t\tMod [{mod.Name}] supports game version {supported.ToWildCard()}, " +
					                    $"but your game version is {gameVersion.ToShortString()}.";
					if (throwForOutOfDateMods && isIncompatible && !isSlightlyOutOfDate) {
						throw new UserErrorException($"{problemStr} Cannot continue.");
					}

					Logger.Warn($"{problemStr} Proceeding anyway, but this can cause issues.");
				}
			}

			// All verified mods go into usableMods.
			Logger.Info($"\t\t->> Found potentially useful [{mod.Name}]: {possibleModPath}/");
			UsableMods.Add(new Mod(mod.Name, possibleModPath, mod.SupportedGameVersion, mod.Dependencies, mod.ReplacedFolders));
		}
	}

	private static bool IsSlightlyOutOfDateModVersion(GameVersion modSupportedVersion, GameVersion installedGameVersion) {
		return modSupportedVersion.FirstPart is not null
		       && modSupportedVersion.SecondPart is not null
		       && modSupportedVersion.ThirdPart is not null
		       && installedGameVersion.FirstPart is not null
		       && installedGameVersion.SecondPart is not null
		       && installedGameVersion.ThirdPart is not null
		       && modSupportedVersion.FirstPart == installedGameVersion.FirstPart
		       && modSupportedVersion.SecondPart == installedGameVersion.SecondPart
		       && installedGameVersion.ThirdPart > modSupportedVersion.ThirdPart;
	}

	private void CacheModNames(string modsPath) {
		if (!Directory.Exists(modsPath)) {
			throw new DirectoryNotFoundException($"Mods directory path is invalid! Is it at: {modsPath} ?");
		}

		foreach (var diskModFile in SystemUtils.GetAllFilesInFolder(modsPath)) {
			if (CommonFunctions.GetExtension(diskModFile) != "mod") {
				continue; // don't read what's not a mod
			}

			var theMod = new ModParser();
			var modFilePath = Path.Combine(modsPath, diskModFile);
			try {
				theMod.ParseMod(modFilePath);
			} catch (Exception e) {
				Logger.Warn(
					$"\t\t\t! Error while caching {modFilePath}! Mod will not be usable for conversions. Exception: {e}");
				continue;
			}
			if (theMod.IsValid()) {
				modCache.TryAdd(theMod.Name, diskModFile);
			} else {
				Logger.Warn($"\t\t\t! Mod at {modFilePath} is invalid.");
			}
		}

		// Metadata mods (Victoria 3, Europa Universalis 5) are folders.
		foreach (var possibleModFolder in SystemUtils.GetAllSubfolders(modsPath)) {
			var metadataFilePath = GetMetadataPath(modsPath, possibleModFolder);
			if (!File.Exists(metadataFilePath)) {
				continue;
			}

			var theMod = new ModParser();
			try {
				theMod.ParseMetadata(metadataFilePath);
			} catch (Exception e) {
				Logger.Warn(
					$"\t\t\t! Error while caching {metadataFilePath}! Mod will not be usable for conversions. Exception: {e}");
				continue;
			}
			if (theMod.IsValid()) {
				modCache.TryAdd(theMod.Name, possibleModFolder);
			} else {
				Logger.Warn($"\t\t\t! Mod at {Path.Combine(modsPath, possibleModFolder)} has invalid metadata.");
			}
		}
	}

	private static string GetMetadataPath(string modsPath, string modFolderName) {
		return Path.Combine(modsPath, modFolderName, ".metadata", "metadata.json");
	}

	private static HashSet<string> CollectDiskModNames(IReadOnlyList<string> gameModPaths) {
		var diskModNames = new HashSet<string>();
		foreach (var gameModPath in gameModPaths) {
			diskModNames.UnionWith(SystemUtils.GetAllFilesInFolder(gameModPath));
			diskModNames.UnionWith(SystemUtils.GetAllSubfolders(gameModPath)); // metadata mods are folders
		}
		return diskModNames;
	}

	private static string NormalizeModPath(string modPath) {
		// EU5 saves record mod folders with a trailing separator, which leaves no mod folder name to look for.
		var hasTrailingSeparator = !string.IsNullOrEmpty(modPath) && (modPath[^1] == '/' || modPath[^1] == '\\');
		return hasTrailingSeparator ? modPath.TrimEnd('/', '\\') : modPath;
	}

	private static void LogMissingMod(Mod mod) {
		string missingModDetails;
		if (string.IsNullOrEmpty(mod.Name)) {
			var workshopName = GetProbableSteamName(mod);
			if (workshopName is not null) {
				missingModDetails = $"mod at {mod.Path} (probable Steam Workshop name: {workshopName})";
			} else {
				missingModDetails = $"mod at {mod.Path}";
			}
		} else if (string.IsNullOrEmpty(mod.Path)) {
			missingModDetails = $"mod [{mod.Name}]";
		} else {
			missingModDetails = $"[{mod.Name}] at {mod.Path}";
		}

		Logger.Warn($"\t\tSavegame uses {missingModDetails}, which is not present on disk. " +
		            $"Skipping at your risk, but this can greatly affect conversion.");
	}

	private bool ShouldSkipModPath(Mod mod, string trimmedModFileName, HashSet<string> diskModNames) {
		if (string.IsNullOrEmpty(trimmedModFileName) || CommonFunctions.GetExtension(trimmedModFileName) == "mod") {
			return false;
		}

		// Metadata mods won't have a .mod file. They are either cached by name without one, or given by their folder's path.
		return modCache.TryGetValue(mod.Name, out var cachedEntry)
			? CommonFunctions.GetExtension(cachedEntry) == "mod"
			: !diskModNames.Contains(trimmedModFileName);
	}

	private void LoadModDirectories(IReadOnlyList<string> gameModPaths, List<Mod> incomingMods) {
		var diskModNames = CollectDiskModNames(gameModPaths);

		foreach (var mod in incomingMods) {
			var modPath = NormalizeModPath(mod.Path);

			// Old-style savegames only contain mod names, so recover their paths from the cache.
			if (modCache.TryGetValue(mod.Name, out var cachedModFileName) &&
			    (string.IsNullOrEmpty(modPath) || !diskModNames.Contains(CommonFunctions.TrimPath(modPath)))) {
				modPath = cachedModFileName;
			}
			var trimmedModFileName = CommonFunctions.TrimPath(modPath);

			// We either have the path as the reference point (in which case we'll read the name ourselves), or the name,
			// in which case we looked up the cached map for the path. If we have neither, that's unusable.
			if (!diskModNames.Contains(trimmedModFileName) && !modCache.ContainsKey(mod.Name)) {
				LogMissingMod(mod);
				continue;
			}

			// If we do have a path incoming from the save, just make sure it's not some abnormality.
			if (ShouldSkipModPath(mod, trimmedModFileName, diskModNames)) {
				continue; // shouldn't be necessary but just in case
			}

			LoadModFromDirectories(mod, trimmedModFileName, modPath, gameModPaths);
		}
	}

	private void LoadModFromDirectories(Mod mod, string trimmedModFileName, string modPath, IReadOnlyList<string> gameModPaths) {
		var isModFile = !string.IsNullOrEmpty(trimmedModFileName) && CommonFunctions.GetExtension(trimmedModFileName) == "mod";
		foreach (var gameModPath in gameModPaths) {
			if (isModFile) {
				if (TryLoadModFile(mod, trimmedModFileName, modPath, gameModPath)) {
					break;
				}
				continue;
			}

			if (TryLoadMetadataMod(mod, trimmedModFileName, modPath, gameModPath)) {
				break;
			}
		}
	}

	private bool TryLoadModFile(Mod mod, string trimmedModFileName, string modPath, string gameModPath) {
		var modFilePath = Path.Combine(gameModPath, trimmedModFileName);
		if (!File.Exists(modFilePath)) {
			return false;
		}

		var theMod = new ModParser();
		try {
			theMod.ParseMod(modFilePath);
		} catch (Exception e) {
			Logger.Warn(
				$"\t\tError while reading {modFilePath}! Mod will not be usable for conversions. Exception: {e}");
			return false;
		}
		ProcessLoadedMod(theMod, mod.Name, trimmedModFileName, modPath, gameModPath);
		return true;
	}

	private bool TryLoadMetadataMod(Mod mod, string trimmedModFileName, string modPath, string gameModPath) {
		// Metadata mods (Victoria 3, Europa Universalis 5) are folders containing .metadata/metadata.json.
		var metadataFilePath = GetMetadataPath(gameModPath, trimmedModFileName);
		if (!File.Exists(metadataFilePath)) {
			return false;
		}

		var metadataMod = new ModParser();
		try {
			metadataMod.ParseMetadata(metadataFilePath);
		} catch (Exception e) {
			Logger.Warn(
				$"\t\tError while reading {metadataFilePath}! Mod will not be usable for conversions. Exception: {e}");
			return false;
		}
		ProcessLoadedMod(metadataMod, mod.Name, trimmedModFileName, modPath, gameModPath, isMetadataMod: true);
		return true;
	}

	private static string? GetProbableSteamName(Mod mod) {
		// Using regex, check if mod path looks like: mod/ugc_<ID>.mod
		// Make the ID a capture group so we can use it to retrieve the mod name.
		var steamModPathRegex = GetSteamModPathRegex();
		var match = steamModPathRegex.Match(mod.Path);
		if (!match.Success) {
			return null;
		}

		var steamId = match.Groups[1].Value;
		Logger.Debug($"Trying to get Steam Workshop name for mod with ID: {steamId}...");

		try {
			// Steam refuses requests that don't look like they come from a browser (missing User-Agent, etc.).
			const string userAgent =
				"Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0.0.0 Safari/537.36";
			using var httpClient = new HttpClient(new HttpClientHandler { AutomaticDecompression = DecompressionMethods.All });
			httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
			httpClient.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en-US,en;q=0.9");
			httpClient.Timeout = TimeSpan.FromSeconds(10);

			var modDetailsUrl = $"https://steamcommunity.com/sharedfiles/filedetails/?id={steamId}";
			var response = httpClient.GetAsync(modDetailsUrl).GetAwaiter().GetResult();
			response.EnsureSuccessStatusCode();
			var responseContent = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();

			var title = GetModTitleRegex().Match(input: responseContent).Groups["Title"].Value;
			const string workshopPrefix = "Steam Workshop::";
			if (title.StartsWith(workshopPrefix)) {
				title = title[workshopPrefix.Length..];
			}
			return title;
		} catch (Exception e) {
			Logger.Debug($"Failed to get probable Steam Workshop name for mod {mod.Path}: {e}");
			return null;
		}
	}

	private void ProcessLoadedMod(ModParser theMod, string modName, string modFileName, string modPath, string modsPath, bool isMetadataMod = false) {
		var modFilePath = Path.Combine(modsPath, modFileName);
		if (!theMod.IsValid()) {
			Logger.Warn($"\t\t\t! Mod at {modFilePath} does not look valid.");
			return;
		}

		if (!TryFixModPath(theMod, modName, modPath, modsPath)) {
			return;
		}

		// file under category.
		FileUnderCategory(theMod, modFilePath, isMetadataMod);
	}

	private static bool TryFixModPath(ModParser theMod, string modName, string modPath, string modsPath) {
		// Expand relative into absolute paths (or at least relative to the converter). This is important for any mod
		// that still has "mod/something" as its path.
		var trimmedPath = CommonFunctions.TrimPath(theMod.Path);
		var pathInModsDirectory = string.IsNullOrEmpty(trimmedPath) ? null : Path.Combine(modsPath, trimmedPath);

		var isCompressed = theMod.IsCompressed();
		if (isCompressed ? File.Exists(theMod.Path) : Directory.Exists(theMod.Path)) {
			return true;
		}

		// Maybe we have a relative path
		if (pathInModsDirectory is not null &&
		    (isCompressed ? File.Exists(pathInModsDirectory) : Directory.Exists(pathInModsDirectory))) {
			// fix this.
			theMod.Path = pathInModsDirectory;
			return true;
		}

		WarnForInvalidPath(theMod, modName, modPath);
		return false;
	}

	private static void WarnForInvalidPath(ModParser theMod, string name, string path) {
		if (string.IsNullOrEmpty(name)) {
			Logger.Warn(
				$"\t\tMod at {path} points to {theMod.Path} which does not exist! Skipping at your risk, but this can greatly affect conversion.");
		} else {
			Logger.Warn(
				$"\t\tMod [{name}] at {path} points to {theMod.Path} which does not exist! Skipping at your risk, but this can greatly affect conversion.");
		}
	}

	private void FileUnderCategory(ModParser theMod, string path, bool isMetadataMod = false) {
		if (isMetadataMod) {
			possibleUncompressedMods.Add(new Mod(theMod.Name, theMod.Path, theMod.SupportedGameVersion, theMod.Dependencies, theMod.ReplacedPaths));
			Logger.Info($"\t\tFound a potential meta-mod [{theMod.Name}] at {theMod.Path}");
		} else if (!theMod.IsCompressed()) {
			possibleUncompressedMods.Add(new Mod(theMod.Name, theMod.Path, theMod.SupportedGameVersion, theMod.Dependencies, theMod.ReplacedPaths));
			Logger.Info(
				$"\t\tFound a potential mod [{theMod.Name}] with a mod file at {path} and itself at {theMod.Path}");
		} else {
			possibleCompressedMods.Add(new Mod(theMod.Name, theMod.Path, theMod.SupportedGameVersion, theMod.Dependencies, theMod.ReplacedPaths));
			Logger.Info(
				$"\t\tFound a compressed mod [{theMod.Name}] with a mod file at {path} and itself at {theMod.Path}");
		}
	}

	private string? UncompressAndReturnNewPath(string modName) {
		foreach (var mod in possibleUncompressedMods) {
			if (mod.Name == modName) {
				return mod.Path;
			}
		}

		foreach (var compressedMod in possibleCompressedMods) {
			if (compressedMod.Name != modName) {
				continue;
			}
			string uncompressedName = Path.GetFileNameWithoutExtension(compressedMod.Path);

			SystemUtils.TryCreateFolder("mods");

			var uncompressedPath = Path.Combine("mods", uncompressedName);
			if (!Directory.Exists(uncompressedPath)) {
				Logger.Info($"\t\tUncompressing: {compressedMod.Path}");
				if (!ExtractZip(compressedMod.Path, uncompressedPath)) {
					Logger.Warn("We're having trouble automatically uncompressing your mod.");
					Logger.Warn($"Please, manually uncompress: {compressedMod.Path}");
					Logger.Warn($"Into converter's folder, mods/{uncompressedName} subfolder.");
					Logger.Warn("Then run the converter again. Thank you and good luck.");
					return null;
				}
			}

			if (Directory.Exists(uncompressedPath)) {
				return uncompressedPath;
			}
			return null;
		}

		return null;
	}

	private static bool ExtractZip(string archive, string path) {
		try {
			ZipFile.ExtractToDirectory(archive, path, overwriteFiles: true);
		} catch (Exception e) {
			Logger.Error($"Extracting zip failed: {e}");
			// Don't leave a partially extracted folder behind, or it'll be mistaken for a usable mod later.
			if (Directory.Exists(path)) {
				SystemUtils.TryDeleteFolder(path);
			}
			return false;
		}

		return true;
	}

	public void SortMods() {
		// Using Kahn's algorithm - https://en.wikipedia.org/wiki/Topological_sorting#Kahn's_algorithm
		var unsortedMods = new List<Mod>(UsableMods);

		// Track incoming edges: dependency name -> names of mods depending on it.
		var incomingDependencies = new Dictionary<string, HashSet<string>>();
		foreach (var mod in unsortedMods) {
			foreach (var dependency in mod.Dependencies) {
				if (!incomingDependencies.TryGetValue(dependency, out var dependents)) {
					dependents = [];
					incomingDependencies[dependency] = dependents;
				}
				dependents.Add(mod.Name);
			}
		}

		// Add mods with no incoming edges to the sorted mods.
		var sortedMods = new List<Mod>();
		while (unsortedMods.Count > 0) {
			var index = unsortedMods.FindIndex(mod => !incomingDependencies.ContainsKey(mod.Name));
			if (index == -1) {
				throw new ArgumentException("A mod dependency was missing.");
			}

			var mod = unsortedMods[index];
			sortedMods.Add(mod);

			foreach (var dependencyName in mod.Dependencies) {
				if (incomingDependencies.TryGetValue(dependencyName, out var dependents)) {
					dependents.Remove(mod.Name);
					if (dependents.Count == 0) {
						incomingDependencies.Remove(dependencyName);
					}
				}
			}

			unsortedMods.RemoveAt(index);
		}

		UsableMods.Clear();
		UsableMods.AddRange(sortedMods);
	}

	[GeneratedRegex("mod/ugc_(\\d+).mod")]
	private static partial Regex GetSteamModPathRegex();
	[GeneratedRegex(@"<title\b[^>]*>\s*(?<Title>[\s\S]*?)</title>", RegexOptions.IgnoreCase, "pl-PL")]
	private static partial Regex GetModTitleRegex();
}