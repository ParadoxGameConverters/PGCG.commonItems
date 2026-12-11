# LocDB fast unread-language skip

## Status

Proposal only. Not applied to [LocDB.cs](../commonItems/Localization/LocDB.cs).

## Idea

When the parser is already in an unread language, data lines cannot produce a localization entry. Check only for a possible new language header, then return before trimming the line, finding a separator, or looking for quotes.

Insert this immediately after the existing `line.Length < 4` guard:

```csharp
if (languageSpecified && currentLanguage is null) {
	if (line.StartsWith("l_", StringComparison.Ordinal)) {
		TryParseLanguageHeader(line.TrimEnd(), 0, ref currentLanguage, ref languageSpecified);
	}
	return new(null, null);
}
```

This preserves language transitions because a line beginning with `l_` is still parsed as a possible header.

## Benchmark

BenchmarkDotNet 0.14.0, .NET 11.0.101, Release build:

| Variant | Mean | Ratio | Allocated |
| --- | ---: | ---: | ---: |
| PR implementation | 5.119 ms | 1.00 | 4.94 MB |
| Fast unread-language skip | 4.565 ms | 0.89 | 4.94 MB |

Input: one file containing 50,000 Korean localization lines followed by an English language header and sentinel entry. Each benchmark ran 5 warm-up and 15 measurement iterations.

This candidate reduces elapsed time by about 10.8% for unread-only sections. It does not reduce managed allocations because file decoding and result containers dominate allocation.

## Validation and caveat

The existing mixed-language regression test now covers transitions from a read language to an unread language and back. If this proposal is accepted, that test also verifies that the early return still allows a later supported header to reactivate parsing.

The benchmark measures an unread-heavy file. Workloads consisting primarily of already-read languages may not benefit, so this should be accepted only if that workload is representative.
