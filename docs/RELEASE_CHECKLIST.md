# 0.10.0 release checklist

- [x] 0.9 source checkpoint, separate versioned output paths and original release digests.
- [x] .NET locked restore and NuGet vulnerability query with transitive dependencies.
- [x] Live Spotify session metadata, actual LRCLIB requests, local imports, controlled transport and deterministic rejection cases.
- [x] Windows loopback, overlay hit testing, native and offscreen render inspection, frame intervals, GPU samples and isolated demonstration recordings.
- [x] Include quick start, changelog, MIT license, third-party notices, limitations, privacy, reporting instructions and hash.
- [x] Clean extraction hash verified, native bundle unpacked, release started, recorded and exited successfully.
- [ ] Confirm 60 Hz tail latency, mixed physical monitors, real lock and suspend, overnight stability, accessibility and Windows 10 on other systems.
- [ ] Obtain owner acceptance before external release. Switch the provider contact to the official public project URL after publication. Never publish this private review bundle.

Run scripts/Package.ps1, verify the extracted executable using scripts/Smoke.ps1, compare SHA256SUMS.txt with the shipped file and verify the ZIP against its adjacent SHA-256. The build is unsigned. Do not change Windows protections.
