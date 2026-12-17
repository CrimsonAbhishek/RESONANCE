# RESONANCE
Music, made visible.

A portable Windows x64 companion for applications that publish Windows media sessions. Start in [Quick start](QUICK_START.md). See [evidence](docs/TEST_REPORT.md) and [open issues](docs/KNOWN_LIMITATIONS.md) before distributing a build.

## Development
Use Windows 10 build 19041 or newer and the .NET 10 SDK. Run from the project root in PowerShell 7.

```powershell
dotnet restore src --locked-mode
dotnet publish src -c Release --no-restore -o artifacts/player
./scripts/Review.ps1
./scripts/Package.ps1
```

The scripts prefer the project-local SDK in .tools if present. The interactive review needs a desktop, at least one published music session, an output device and a default display. It plays a short low-level tone, opens a click-through overlay, briefly takes full screen and captures the application's own surfaces in artifacts. Keep that directory private. The release omits the review harness, screenshots and development SDK. See [architecture](docs/ARCHITECTURE.md), [decisions](docs/DECISIONS.md) and [handoff](docs/PRODUCTION_STATE.md).

Original contributions use MIT. Bundled dependencies retain their own terms. No media content is included.
