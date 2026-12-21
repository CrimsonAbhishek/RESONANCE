# RESONANCE · Symphony 0.11.1

**Music, made visible.** A local Windows music companion with an album-derived moving canvas, timed typography, ambient clock and optional desktop lighting.

[Download the portable Windows x64 ZIP](https://github.com/CrimsonAbhishek/RESONANCE/releases/latest/download/RESONANCE-0.11.1-win-x64.zip) and see [verification results](docs/CLARITY_TESTS.md).

Extract the win-x64 ZIP and run RESONANCE.exe. Choose RESONANCE Library in the source menu to import local files or follow an external session. Press **E** for the signature player, **3** for Lyric Theatre or **4** for Ambient Cinema. Press the comma key to open preferences. See [Quick start](QUICK_START.md), [privacy](PRIVACY.md) and [known limits](docs/KNOWN_LIMITATIONS.md).

Targets Windows 10 2004 (build 19041) or later and Windows 11, x64. Portable, self-contained and unsigned. No installer, elevated privileges, account, startup task, remote update or telemetry. Local playback uses Windows codecs. External controls depend on the selected session.

![Living Cinema with original test artwork](docs/screens/Living.png)

[Library](docs/screens/Library.png) · [Cinema Fill](docs/screens/Fill.png) · [Lyric Theatre](docs/screens/Words.png)

## Build locally

Use a supported .NET 10 SDK on Windows x64, Git and PowerShell 7. Run commands from the source root. The reference build used 10.0.405. Checked-in pixel shaders are compiled from the adjacent HLSL with Windows D3DCompiler. Run the shader step after changing HLSL.

```powershell
dotnet restore src --locked-mode
./scripts/CompileShader.ps1
dotnet build src -c Release --no-restore
./scripts/Review.ps1 tests
./scripts/Package.ps1
```

Package publishes a self-contained single executable with separate documentation and licence notices, computes checksums and extracts the archive for inspection. The output is releases/RESONANCE-0.11.1. To test in an isolated local profile, launch with `--portable` from a writable directory.

## Optional service identification

Source builds are local-only until the maintainer supplies their own real developer identification. Set the MSBuild properties `LyricsClientContact` and `ArtworkClientContact` for the services being enabled. For example, define each in a PropertyGroup in a local Project file at .tools/Provider.props and .tools/Artwork.props respectively. Both files are ignored. Use an authorized developer email or a public project URL accepted by the service. Identification is visible inside the compiled binary. Never use credentials. Before public distribution replace private build contacts with the official project URL wherever accepted and review service terms again. Each service still requires user consent at runtime.

## Validation

Use the tests, visual, gallery, transport, record, performance or soak argument to scripts/Review.ps1 in an interactive Windows session. Review code compiles only with Review=true. Tests use separate settings under artifacts/c11. Windows tests create a temporary private media publisher and test windows. Visual runs briefly use the default output, overlays, full screen and the network. Keep the desktop clear and private. The local gallery and shipping studies require earlier private artwork inputs which are intentionally excluded. Without them core regression tests still work and visual fixtures have missing art. Recording requires a local Python installation with Pillow and FFmpeg with libx264. These developer tools are excluded from distribution.

See the [architecture](docs/ARCHITECTURE.md), [design system](docs/DESIGN_SYSTEM.md), [test report](docs/TEST_REPORT.md) and [release checklist](docs/RELEASE_CHECKLIST.md). Original code and assets use the [MIT licence](LICENSE). Third-party components and media retain their own terms.
