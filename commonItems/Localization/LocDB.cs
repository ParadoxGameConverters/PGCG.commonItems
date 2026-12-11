using commonItems.Collections;
using commonItems.Mods;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace commonItems.Localization;

public class LocDB : IdObjectCollection<string, LocBlock> {
	private const int EstimatedKeysPerFile = 100;
	private readonly string baseLanguage;
	private readonly string[] otherLanguages;
	private readonly string baseLanguageHeader;
	private readonly string[] otherLanguageHeaders;
	private readonly string baseLanguageFileSuffix;
	private readonly string[] otherLanguageFileSuffixes;

	public LocDB(string baseLanguage, params string[] otherLanguages) {
		this.baseLanguage = baseLanguage;
		this.otherLanguages = otherLanguages;
		baseLanguageHeader = $"l_{baseLanguage}:";
		otherLanguageHeaders = new string[otherLanguages.Length];
		for (var i = 0; i < otherLanguages.Length; ++i) {
			otherLanguageHeaders[i] = $"l_{otherLanguages[i]}:";
		}
		baseLanguageFileSuffix = $"l_{baseLanguage}";
		otherLanguageFileSuffixes = new string[otherLanguages.Length];
		for (var i = 0; i < otherLanguages.Length; ++i) {
			otherLanguageFileSuffixes[i] = $"l_{otherLanguages[i]}";
		}
	}

	public void ScrapeLocalizations(ModFilesystem modFS) {
		Logger.Info("Reading Localization...");

		var files = modFS.GetAllFilesInFolderRecursive("localization")
			.Where(file => "yml".Equals(CommonFunctions.GetExtension(file.RelativePath), StringComparison.Ordinal))
			.ToList();

		// Pre-allocate dictionary capacity based on estimated keys per file
		var estimatedTotalKeys = files.Count * EstimatedKeysPerFile;
		if (dict is Dictionary<string, LocBlock> dictionary && dictionary.Count == 0) {
			dictionary.EnsureCapacity(estimatedTotalKeys);
		}

		var locLinesCount = ScrapeFilesParallel(files);
		
		Logger.Info($"{locLinesCount} localization lines read.");
	}

	private int ScrapeFilesParallel(List<ModFSFileInfo> files) {
		if (files.Count == 0) {
			return 0;
		}

		// Read all files in parallel into temporary dictionaries
		var fileResults = new ConcurrentDictionary<int, (Dictionary<string, Dictionary<string, string>> keyLangLocs, int lineCount)>();
		
		Parallel.For(0, files.Count, i => {
			var filePath = files[i].AbsolutePath;
			try {
				// The whole file is decoded at once, and its lines are read as spans of the text.
				var text = File.ReadAllText(filePath);
				var currentLanguage = DetermineLanguageFromFileName(filePath);
				var result = ScrapeTextToTempDict(text, currentLanguage);
				fileResults[i] = result;
			} catch (Exception e) {
				Logger.Warn($"Could not parse localization file {filePath}: {e}");
				fileResults[i] = (new Dictionary<string, Dictionary<string, string>>(), 0);
			}
		});

		// Merge results in the correct order (later files override earlier ones)
		var totalLines = 0;
		for (int i = 0; i < files.Count; i++) {
			if (!fileResults.TryGetValue(i, out var result)) {
				continue;
			}

			foreach (var (key, langLocs) in result.keyLangLocs) {
				if (dict.TryGetValue(key, out var locBlock)) {
					foreach (var (language, loc) in langLocs) {
						locBlock[language] = loc;
					}
				} else {
					var newBlock = new LocBlock(key, baseLanguage);
					foreach (var (language, loc) in langLocs) {
						newBlock[language] = loc;
					}
					dict.Add(key, newBlock);
				}
			}
			totalLines += result.lineCount;
		}

		return totalLines;
	}

	private (Dictionary<string, Dictionary<string, string>> keyLangLocs, int lineCount) ScrapeTextToTempDict(
		string text,
		string? currentLanguage = null
	) {
		var keyLangLocs = new Dictionary<string, Dictionary<string, string>>(capacity: EstimatedKeysPerFile);
		var linesRead = 0;
		bool languageSpecified = currentLanguage != null;

		var remaining = text.AsSpan();
		while (!remaining.IsEmpty) {
			var line = TakeLine(ref remaining);
			var (key, loc) = DetermineKeyLocalizationPair(line, ref currentLanguage, ref languageSpecified);
			if (currentLanguage is null || key is null || loc is null) {
				continue;
			}

			if (!keyLangLocs.TryGetValue(key, out var langLocs)) {
				langLocs = [];
				keyLangLocs[key] = langLocs;
			}
			langLocs[currentLanguage] = loc;
			++linesRead;
		}

		return (keyLangLocs, linesRead);
	}

	// Lines end where StreamReader.ReadLine ends them: at '\n', '\r' or "\r\n".
	private static ReadOnlySpan<char> TakeLine(ref ReadOnlySpan<char> text) {
		var lineEnd = text.IndexOfAny('\r', '\n');
		if (lineEnd == -1) {
			var lastLine = text;
			text = [];
			return lastLine;
		}

		var line = text[..lineEnd];
		var nextLineStart = lineEnd + 1;
		if (text[lineEnd] == '\r' && nextLineStart < text.Length && text[nextLineStart] == '\n') {
			++nextLineStart;
		}
		text = text[nextLineStart..];
		return line;
	}

	/// <summary>
	/// Scrapes file for localization lines.
	/// </summary>
	/// <param name="filePath">Path to the file to be read.</param>
	/// <returns>Count of read loc lines.</returns>
	public int ScrapeFile(string filePath) {
		try {
			using var stream = File.OpenText(filePath);
			var reader = new BufferedReader(stream);
			return ScrapeStream(reader, DetermineLanguageFromFileName(filePath));
		} catch (Exception e) {
			Logger.Warn($"Could not parse localization file {filePath}: {e}");
			return 0;
		}
	}
	public int ScrapeStream(BufferedReader reader, string? currentLanguage = null) {
		var linesRead = 0;
		bool languageSpecified = currentLanguage != null;

		while (!reader.EndOfStream) {
			var line = reader.ReadLine();
			var (key, loc) = DetermineKeyLocalizationPair(line.AsSpan(), ref currentLanguage, ref languageSpecified);
			if (currentLanguage is null) {
				continue;
			}
			if (key is null || loc is null) {
				continue;
			}

			if (dict.TryGetValue(key, out var locBlock)) {
				locBlock[currentLanguage] = loc;
			} else {
				var newBlock = new LocBlock(key, baseLanguage) { [currentLanguage] = loc };
				dict.Add(key, newBlock);
			}
			++linesRead;
		}

		return linesRead;
	}
	private KeyValuePair<string?, string?> DetermineKeyLocalizationPair(
		ReadOnlySpan<char> line,
		ref string? currentLanguage,
		ref bool languageSpecified
	) {
		if (line.Length < 4) {
			return new(null, null);
		}

		var span = line.TrimEnd();
		var start = span.Length - span.TrimStart().Length;
		if (start == span.Length || span[start] == '#') {
			return new(null, null);
		}

		var separatorIndex = span[start..].IndexOf(':');
		if (separatorIndex == -1) return new(null, null);
		separatorIndex += start;

		if (TryParseLanguageHeader(span, start, ref currentLanguage, ref languageSpecified)) {
			return new(null, null);
		}

		if (!languageSpecified) {
			Logger.Warn($"Scraping loc line [{line.ToString()}] without language specified!");
			return new(null, null);
		}
		if (currentLanguage is null) {
			// The line is in a language that isn't read, so its key and value are never used.
			return new(null, null);
		}

		if (!TryParseKeyAndValue(span, separatorIndex, out var keyOut, out var valueOut)) {
			return new(null, null);
		}

		return new(keyOut, valueOut);
	}

	private bool TryParseLanguageHeader(ReadOnlySpan<char> span, int start, ref string? currentLanguage, ref bool languageSpecified) {
		if (!span[start..].StartsWith("l_", StringComparison.Ordinal)) return false;

		// Only a bare "l_language:" line, optionally followed by a comment, is a header.
		// Keys such as l_german:1 "Deutsch" also start with l_.
		var headerCandidate = span[start..];
		var commentIndex = headerCandidate.IndexOf('#');
		if (commentIndex >= 0) headerCandidate = headerCandidate[..commentIndex];
		headerCandidate = headerCandidate.TrimEnd();
		if (headerCandidate.IsEmpty || headerCandidate[^1] != ':') {
			return false;
		}

		languageSpecified = true;
		if (headerCandidate.SequenceEqual(baseLanguageHeader.AsSpan())) {
			currentLanguage = baseLanguage;
			return true;
		}
		for (var i = 0; i < otherLanguageHeaders.Length; ++i) {
			if (!headerCandidate.SequenceEqual(otherLanguageHeaders[i].AsSpan())) {
				continue;
			}
			currentLanguage = otherLanguages[i];
			return true;
		}

		currentLanguage = null; // a header for a language that isn't read
		return true;
	}

	private bool TryParseKeyAndValue(ReadOnlySpan<char> span, int separatorIndex, out string? key, out string? value) {
		key = null;
		value = null;
		var valueSpan = span[(separatorIndex + 1)..];
		var quoteIndex = valueSpan.IndexOf('"');
		var quote2Index = valueSpan.LastIndexOf('"');
		if (quoteIndex == -1 || quote2Index == -1 || quote2Index - quoteIndex == 0) return false;

		var keySpan = span[..separatorIndex];
		var keyStart = 0;
		while (keyStart < keySpan.Length && char.IsWhiteSpace(keySpan[keyStart])) ++keyStart;
		if (keyStart >= keySpan.Length) return false;
		key = new string(keySpan[keyStart..]);
		value = new string(valueSpan[(quoteIndex + 1)..quote2Index]);
		return true;
	}
	
	private string? DetermineLanguageFromFileName(string fileName) {
		string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);

		if (fileNameWithoutExtension.EndsWith(baseLanguageFileSuffix, StringComparison.Ordinal)) {
			return baseLanguage;
		}
		for (var i = 0; i < otherLanguageFileSuffixes.Length; ++i) {
			if (fileNameWithoutExtension.EndsWith(otherLanguageFileSuffixes[i], StringComparison.Ordinal)) {
				return otherLanguages[i];
			}
		}
		
		return null;
	}
	
	public LocBlock? GetLocBlockForKey(string key) {
		return dict.TryGetValue(key, out var locBlock) ? locBlock : null;
	}
	public LocBlock AddLocBlock(string key) {
		dict[key] = new LocBlock(key, baseLanguage);
		return dict[key];
	}
	
	public void AddLocForKeyAndLanguage(string key, string language, string loc) {
		if (dict.TryGetValue(key, out var locBlock)) {
			locBlock[language] = loc;
		} else {
			var newBlock = new LocBlock(key, baseLanguage) { [language] = loc };
			dict.Add(key, newBlock);
		}
	}
}