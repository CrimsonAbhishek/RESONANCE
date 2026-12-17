# RESONANCE  /  Renaissance 0.10.0
Music, made visible.

A local-first x64 Windows companion for music apps that publish Windows media sessions. [Quick start](QUICK_START.md) · [Privacy](PRIVACY.md) · [Test evidence](docs/TEST_REPORT.md) · [Known limitations](docs/KNOWN_LIMITATIONS.md)

Run releases/RESONANCE-0.10.0/RESONANCE.exe. The player reads the current media session. It does not stream music, supply a catalog or require Spotify developer access. The right to use artwork and lyrics stays with the respective owners. Only the application's original code and assets are licensed here under MIT.

## Build

Use x64 Windows 10 build 19041+ or Windows 11, PowerShell 7 and .NET SDK 10. The scripts prefer a project-local .tools/dotnet.exe if available. From the repository root run

```powershell
dotnet restore src --locked-mode
./scripts/CompileShader.ps1
dotnet build src -c Release --no-restore
./scripts/Review.ps1 tests
./scripts/Package.ps1
./scripts/Smoke.ps1 -Exe (Get-Content artifacts/r10/clean.txt -Raw).Trim()
```

The precompiled Perimeter.ps is checked in. Rebuild it after editing the HLSL. The compiler uses the Windows D3DCompiler library. The package includes the .NET desktop runtime. The review harness is conditional and is excluded from publishing.

## Optional provider identification

Supply a real project URL or a dedicated authorized developer contact as the MSBuild property **LyricsClientContact**. A private .tools/Provider.props with Project → PropertyGroup → LyricsClientContact is supported. This value is embedded as publicly readable assembly metadata. Never put a secret there. The owner's portable build is configured. Independent source builds without identification can import lyrics offline and display a clear provider state. No contact entry is needed in the UI. At publication replace the local identifier with the genuine repository URL and repeat the live tests.

## Evidence

Run ./scripts/Review.ps1 with one mode. **tests** checks deterministic regressions and a private SMTC publisher. **visual** briefly plays a low-level tone, opens an overlay and writes private screenshots. It can query LRCLIB for the specified tracks and an eligible live Spotify session. **record** and **transport** need Python 3, Pillow and FFmpeg with libx264 on PATH. **performance** samples WPF and Windows GPU counters. **soak** cycles effects and layouts. These tests open real windows. Use a private interactive desktop. Review mode uses its own fixture profiles under artifacts/r10.

The internal visual run reused album regions from the owner's 0.9 Spotify captures in artifacts/spotify.png and REVIEW_PACKAGE/PNG/01-Compact.png. These are intentionally excluded from the source archive. Absent inputs fall back to the missing-cover experience. Do not publish private capture outputs.

Read the [architecture](docs/ARCHITECTURE.md), [design system](docs/DESIGN_SYSTEM.md), [decisions](docs/DECISIONS.md) and [handoff](docs/PRODUCTION_STATE.md).
