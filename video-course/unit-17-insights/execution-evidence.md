# Lab 17 execution and edit evidence

Re-cut and retitled on 2026-11-27: "From finding to regression test". Code baseline `4e5a6d3`. Synthetic narration. **No generated Insights finding was retrieved, because the project has no Insights monitor; none is shown or claimed. No monitor was created.**

## What was actually done (2026-11-27, Azure CLI identity, read-only)

| Command | Result |
|---|---|
| `FoundryInsights --help` | Prints the two read modes |
| `FoundryInsights http://localhost --list-monitors` | Rejected locally, exit 1 |
| `FoundryInsights $endpoint --list-monitors caesarea-operations` | `{"kind":"completion","complete":true,"count":0}` |
| `FoundryInsights $endpoint --list-monitors` | `{"kind":"completion","complete":true,"count":0}` |
| `FoundryInsights $endpoint no-such-monitor` | `complete:false`, HTTP 404 NotFound, exit 2 (the error path, shown as such) |
| Built test executable, the two specialist-transport tests | Headers after 11,009.9 ms → 200; one 503 attempt; Total 2, Failed 0 |

The reader was run from its existing build (`dotnet tools/FoundryInsights/bin/Debug/net11.0/FoundryInsights.dll`); the cards show the equivalent documented `dotnet run --no-build --project tools/FoundryInsights --` form. The tests were run from the existing test build (26 Nov), not rebuilt, because the demo services were running.

## Sources

- `evidence/*.txt` — masked real output. `03-missing-monitor.txt` summarizes the repeated JSON error body in one labelled line. `04-regression-tests.txt` keeps the test start/finish, HTTP timing, retry-attempt and summary lines; the complete log is `04-regression-tests-full.txt`.
- Raw output: `../production-batch/evidence/live-20261127/17-*` (git-ignored).
- Cards: brand cards, terminal-style cards from the masked output, code cards with real lines of `tools/FoundryInsights/Program.cs`, `FoundryInsights.csproj` and `Tests/Caesarea.Deterministic.Tests/OperationsAgentApiTests.cs`. Rebuild with `python build-cards.py` and `python build-shots.py`.
- Two clips of the real Lab 11 runs (failed consultation in `windows-10b-11.mp4` 546–552 s, later successful one in `windows-11-12.mp4` 110–118 s), both already used in the previous cut. `windows-16-17.mp4` is no longer used.

Automated media verification checks decoding, streams, caption bounds and chapter alignment; an every-distinct-frame pass of the new export was reviewed. These do not replace the author's own review.
