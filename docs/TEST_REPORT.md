# Windows desktop test report · 17 December 2026

Windows 11 build 26200, x64, one 1920 × 1080 display. .NET SDK 10.0.405, runtime 10.0.16. Review build compiled without warnings or errors. Logs in artifacts/report.txt, gpu.txt, smoke.txt and probe.txt. Test code is excluded from release.

## What ran

- Real sessions included Edge, mpv, Brave and Spotify during discovery. The final regression switched among mpv, Brave and Spotify. Spotify supplied a paused track, artwork and duration of 432.56 s. No tier information was collected and no commands were directed to the owner's players.
- A private Windows MediaPlayer fixture with a unique title received Play, Pause, Next, Previous and a 12-second seek through the system API. Separate timing calculations checked pause and resume. No Spotify Free transport claim follows from that fixture.
- A 550 ms low-volume tone reached real endpoint loopback. Final mixed-output RMS was 0.012. Synthetic 94 Hz bass and subsequent silence passed. One second of synthetic samples took 14.17 ms wall time. The FFT acquisition window is 42.7 ms at 48 kHz. End-to-end visible latency remains unmeasured.
- Plain, repeated, offset and enhanced LRC, backward position, malformed cache, local reload, invalid settings, JSON persistence, simulated HTTP failure and absent developer identification passed. No metadata was sent to a real lyric provider.
- Click-through window style, hit testing and unchanged foreground passed with full-screen suppression explicitly off. A prior run found no overlay with suppression enabled. Shell windows are now excluded from detection. Physical multi-display behavior remains unverified.
- Ambient entry and restoration passed. Idle threshold arithmetic passed. Actual unattended activation, lock and sleep were not exercised.

## Visual evidence

Private captures in artifacts include spotify.png, wide.png, live.png, ambient.png, settings.png, overlay.png, empty.png, error.png, long.png, tone14.png, tone245.png and lyrics0.png through lyrics9.png. Live is a PrintWindow capture from the extracted app. Others render running WPF surfaces. Music artwork is supplied by sessions. Lyrics use original test lines unrelated to the displayed song. Empty, long-title, error, light and dark cases are fixtures. Overlay is shown against a test charcoal backing for alpha inspection. The 1.5× offscreen render is not a physical DPI change. Inspected representative captures. No claim of exhaustive motion review.

## Measurements

| Check | Observed |
| --- | --- |
| First smoke, paused player, 5 seconds | 0.22% normalized CPU, 148.8 MiB working set |
| Final ZIP to first visible window, fresh extraction | 1.823 s, 80 ms polling |
| Final compact player, active source, 5 seconds | 0.55% CPU, 158.4 MiB working set, exit 0 |
| Animated review with desktop overlay, 4 seconds | 1.07% CPU, 207 MiB working set |
| WPF rendering callbacks during overlay test | 312 samples, median 11.39 ms, p95 24.37 ms |
| Peak engine per process per sample across review | 38 GPU samples, mean 6.05%, maximum 14.32% |
| One-minute effects run | Managed heap after GC 4,846,528 to 4,810,488 bytes, handles 889 to 877 |

CPU is process time divided by elapsed time and logical processor count. Callback spacing describes compositor events, not displayed frame intervals. GPU readings use Windows GPU Engine counters for the review process, excluding DWM. Test windows were short and other applications were running. The p95 exceeds a 60 Hz budget. No sustained frame-rate or leak-free guarantee.

## Packaging

NuGet audit including transitive dependencies reported no known vulnerable packages from nuget.org at build time. This does not cover all Windows or runtime vulnerabilities. Confirmed Windows SDK projection DLLs on the Microsoft redistributable list. Extracted ZIP binary SHA-256 matched the release copy. The new directory and empty bundle extraction cache were on this development PC, not a clean Windows VM.

Executable SHA-256 B36918CC0DE383A322AF2688A80F44E85992BBFD1999B2A14AF91C0E830889F7

ZIP SHA-256 3B6610A34A65F4BA398DC4EAB6962B2C28A204FE2BA9226D9B20BCA9A81F6FB9
