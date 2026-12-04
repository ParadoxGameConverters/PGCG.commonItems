using commonItems.Collections;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using IOPath = System.IO.Path;

namespace commonItems.Mods;

public sealed partial class ModParser : Parser {
	public string Name { get; private set; } = "";
	public string Path { get; set; } = "";
	public GameVersion? SupportedGameVersion { get; private set; }

	private bool compressed = false;
	public OrderedSet<string> Dependencies { get; } = [];
	public OrderedSet<string> ReplacedPaths { get; } = [];

	public void ParseMod(BufferedReader reader) {
		RegisterKeys();
		ParseStream(reader);
		ClearRegisteredRules();
		CheckIfCompressed();
	}
	public void ParseMod(string fileName) {
		RegisterKeys();
		ParseFile(fileName);
		ClearRegisteredRules();
		CheckIfCompressed();
	}

	public void ParseMetadata(Stream stream) {
		using var jsonDocument = JsonDocument.Parse(stream);
		ParseMetadataJson(jsonDocument.RootElement);
	}

	public void ParseMetadata(string fileName) {
		// Path is the last two components of the mod's folder, so it can later be resolved against the mods directory.
		var metadataFolder = IOPath.GetDirectoryName(fileName);
		var modFolderPath = string.IsNullOrEmpty(metadataFolder) ? null : IOPath.GetDirectoryName(metadataFolder);
		if (modFolderPath is not null) {
			var modFolderName = IOPath.GetFileName(modFolderPath);
			var parentFolderName = IOPath.GetFileName(IOPath.GetDirectoryName(modFolderPath));
			Path = string.IsNullOrEmpty(parentFolderName) ? modFolderName : IOPath.Combine(parentFolderName, modFolderName);
		}

		// Like the .mod parser, a missing metadata file leaves everything but the path empty.
		if (!File.Exists(fileName)) {
			return;
		}

		using var jsonDocument = JsonDocument.Parse(File.ReadAllText(fileName));
		ParseMetadataJson(jsonDocument.RootElement);
	}

	private void ParseMetadataJson(JsonElement root) {
		if (root.TryGetProperty("name", out var nameElement) && nameElement.ValueKind == JsonValueKind.String) {
			Name = (nameElement.GetString() ?? string.Empty).RemQuotes();
		}

		if (root.TryGetProperty("game_custom_data", out var gameCustomData) &&
		    gameCustomData.ValueKind == JsonValueKind.Object &&
		    gameCustomData.TryGetProperty("replace_paths", out var replacePaths) &&
		    replacePaths.ValueKind == JsonValueKind.Array) {
			foreach (var replacePath in replacePaths.EnumerateArray()) {
				if (replacePath.ValueKind == JsonValueKind.String) {
					ReplacedPaths.Add(replacePath.GetString() ?? string.Empty);
				}
			}
		}
	}
	private void CheckIfCompressed() {
		if (string.IsNullOrEmpty(Path)) {
			return;
		}

		var ending = CommonFunctions.GetExtension(Path);
		compressed = ending is "zip" or "bin";
	}
	public bool IsValid() {
		return !string.IsNullOrEmpty(Name) && !string.IsNullOrEmpty(Path);
	}
	public bool IsCompressed() {
		return compressed;
	}

	private void RegisterKeys() {
		RegisterKeyword("name", reader => Name = reader.GetString());
		RegisterRegex(GetPathOrArchiveRegex(), reader => Path = reader.GetString());
		RegisterKeyword("dependencies", reader => Dependencies.UnionWith(reader.GetStrings()));
		RegisterKeyword("replace_path", reader => ReplacedPaths.Add(reader.GetString()));
		RegisterKeyword("supported_version", reader => SupportedGameVersion = new(reader.GetString()));
		this.IgnoreUnregisteredItems();
	}

	[GeneratedRegex("path|archive")]
	private static partial Regex GetPathOrArchiveRegex();
}