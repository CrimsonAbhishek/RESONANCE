# RESONANCE · Polaris 0.12.1

**Music, made visible.** A free, open-source Windows music player. Play your files, discover eligible Audius recordings or follow Windows media sessions. The player combines Living Canvas, Lyric Theatre, Cinema and optional screen-edge lighting.

[Published builds](https://github.com/CrimsonAbhishek/RESONANCE/releases/latest) · [Quick start](QUICK_START.md) · [Verification](docs/TEST_REPORT.md) · [Privacy](PRIVACY.md) · [Limitations](docs/KNOWN_LIMITATIONS.md)

Polaris is a review candidate. The published build may be older. Extract the Windows x64 ZIP to a new folder. Run RESONANCE.exe, then press **B** to browse. Double-click a song to play. External audio apps remain under your control. Press **2** for Cinema, **3** for lyrics, **4** for ambient and **F11** for fullscreen.

**New in 0.12.1** · Automatic Cinema protects cover detail at the current display size. Local playback can drive the visuals from this process alone on supported Windows builds. Discover now includes artist and album search, related tracks and additional pages. Use Disconnect to revoke online access.

![Library with original test covers](docs/polaris121/Home.png)

[Albums](docs/polaris121/Albums.png) · [Artists](docs/polaris121/Artists.png) · [Queue](docs/polaris121/Queue.png) · [Playlists](docs/polaris121/Playlists.png) · [Living Canvas](docs/polaris121/Cinema-300.png) · [Cinema](docs/polaris121/Cinema-3200.png) · [Lyric Theatre](docs/polaris121/Theatre.png)

## Build on Windows

Windows 10 build 19041 or newer, x64. Use the .NET 10 SDK and PowerShell 7. The tested SDK is 10.0.405. The locked runtime pack must match. Run from the repository root.

```powershell
dotnet restore src --locked-mode
./scripts/Check.ps1
./scripts/Package.ps1
./scripts/Smoke.ps1
```

Pixel shaders are checked in. Run scripts/CompileShader.ps1 after changing HLSL. scripts/Source.ps1 archives committed HEAD. Builds identify this project by its public URL. Forks must use their own accurate identifiers and review provider conditions. Consent is still required.

## Verify

The Windows workflow uses a locked restore and dependency audit. Check.ps1 builds Release and runs offline assertions, then Package.ps1 publishes locally and verifies the extracted executable. CI excludes real playback, online requests, desktop interaction and GPU tests.

For the following checks use an interactive Windows desktop. Put FFmpeg on PATH and install Python with Pillow for the optional fixture generator. Generate only synthetic test files in artifacts/p121/native using `python scripts/Fixtures.py`. Run `./scripts/Review.ps1 tests`, then `native`. The native run plays tones, opens windows and tests fullscreen. The separate `endurance` and `performance` modes exercise playback and rendering. Use `tour121` for original fixture captures and `isolation` to compare process capture with a separate test sound. The explicit `stream` test uses Audius and its content network, plays an eligible track and captures private UI images and silent video. Review its [API terms](https://audius.co/documents/ApiTerms.pdf) and [privacy policy](https://audius.co/documents/PrivacyPolicy.pdf) first. Legacy gallery scripts may require unavailable private inputs. Do not commit profiles or provider media.

See [architecture](docs/ARCHITECTURE.md), [security](SECURITY.md), [MIT licence](LICENSE) and [third-party notices](THIRD_PARTY_NOTICES.md).
