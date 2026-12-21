# RESONANCE · Polaris 0.12.0

**Music, made visible.** A free, open-source Windows music player. Play your files, discover eligible Audius recordings or follow Windows media sessions. The player combines Living Canvas, Lyric Theatre, Cinema and optional screen-edge lighting.

[Published builds](https://github.com/CrimsonAbhishek/RESONANCE/releases/latest) · [Quick start](QUICK_START.md) · [Verification](docs/TEST_REPORT.md) · [Privacy](PRIVACY.md) · [Limitations](docs/KNOWN_LIMITATIONS.md)

Polaris is a review candidate. The published build may be older. Extract the Windows x64 ZIP to a new folder. Run RESONANCE.exe, then press **B** to browse. Double-click a song to play. External audio apps remain under your control. Press **2** for Cinema, **3** for lyrics, **4** for ambient and **F11** for fullscreen.

![Library with original test covers](docs/polaris/Home.png)

[Albums](docs/polaris/Albums.png) · [Artists](docs/polaris/Artists.png) · [Queue](docs/polaris/Queue.png) · [Playlists](docs/polaris/Playlists.png) · [Living Canvas](docs/polaris/Living.png) · [Cinema](docs/polaris/Fill.png) · [Lyric Theatre](docs/polaris/Words.png)

## Build on Windows

Windows 10 build 19041 or newer, x64. Use the .NET 10 SDK and PowerShell 7. The tested SDK is 10.0.405. The locked runtime pack must match. Run from the repository root.

```powershell
dotnet restore src --locked-mode
dotnet build src -c Release --no-restore
./scripts/Package.ps1
./scripts/Smoke.ps1
```

Pixel shaders are checked in. Run scripts/CompileShader.ps1 after changing HLSL. scripts/Source.ps1 archives committed HEAD. Builds identify this project by its public URL. Forks must use their own accurate identifiers and review provider conditions. Consent is still required.

## Verify

Use an interactive Windows desktop. Put FFmpeg on PATH and install Python with Pillow for the optional fixture generator. Generate only synthetic test files in artifacts/p12/native using `python scripts/Fixtures.py`. Run `./scripts/Review.ps1 tests`, then `native`. The native run plays tones, opens windows and tests fullscreen. The separate `endurance` and `performance` modes exercise playback and rendering. The explicit `stream` test uses Audius and its content network, plays an eligible track and captures a private UI image. Review its [API terms](https://audius.co/documents/ApiTerms.pdf) and [privacy policy](https://audius.co/documents/PrivacyPolicy.pdf) first. Legacy gallery scripts may require unavailable private inputs. Do not commit profiles or provider media.

See [architecture](docs/ARCHITECTURE.md), [security](SECURITY.md), [MIT licence](LICENSE) and [third-party notices](THIRD_PARTY_NOTICES.md).
