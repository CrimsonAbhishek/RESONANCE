# RESONANCE 0.10.0  /  verification report

18 December 2026 · Windows 11 build 26200 · x64 · one 1920 × 1080 display reporting 143 Hz · RTX 3060 · WPF tier 2 · .NET 10 SDK 10.0.405. Times are observations on this system. The app is an unsigned owner-review release candidate.

## Portable release

The self-contained executable is at D:\AURA\releases\RESONANCE-0.10.0\RESONANCE.exe. The portable archive includes the EXE, quick start, terms, third-party notices and supporting documents. Package.ps1 checked its 14-file inventory, extracted to a new directory and compared SHA-256. Smoke.ps1 launched the extracted EXE with a new native runtime extraction folder. After temporarily selecting Spotify in RESONANCE the main HWND appeared after 1240 ms. Five seconds of paused playback after settling measured 158.04 MiB working set and 0.052% total-machine CPU. Native window capture succeeded, both tested processes exited with code 0 and the original preferences were restored. This is a clean folder on the same Windows installation, not a fresh PC.

- EXE SHA-256  D707A0C267F4437987599B8AE3BDBCE011DC8BA9892624A5E399AE484A328C30
- Portable ZIP SHA-256  E16A5A875D030679C53A7AA7A081FBD83AAF547CE24844E6479BB1B367EAE1E6
- 0.9 EXE SHA-256 rechecked  B36918CC0DE383A322AF2688A80F44E85992BBFD1999B2A14AF91C0E830889F7
- 0.9 ZIP SHA-256 rechecked  3B6610A34A65F4BA398DC4EAB6962B2C28A204FE2BA9226D9B20BCA9A81F6FB9

Locked restore succeeded. NuGet's direct and transitive vulnerability check reported no known vulnerable packages from api.nuget.org in this query. See THIRD_PARTY_NOTICES.md for versions and redistribution records. This check cannot guarantee the absence of vulnerabilities.

## Functional evidence

The final Release configuration review build completed with zero warnings and errors. The tests mode reported **32 passed assertions**, excluding the completion marker. It ran under a separate fixture profile. The harness recorded one skipped foreground-dependent branch.

| Area | Evidence and boundaries |
| --- | --- |
| Live session | Spotify exposed Notion by The Rare Occasions and supplied 300 × 300 artwork. The release film uses the selected real session. No account tier was inferred, and no Spotify playback commands were issued. |
| Real lyrics requests | The running review build returned 30 timed lines for that session. Separate permitted requests with controlled Tame Impala metadata returned 72 lines for One More Hour and 38 for Loser. No test of audio-to-word accuracy or playback of those two songs in Spotify is implied. Downloaded song text is excluded. |
| Local and fake provider tests | UTF-8 playback data, enhanced words and offsets, mixed tags, backward seeks, malformed timing, corrupted files, duration-aware offline copies, deduplication, stale completion, negative cache, network failure, missing identification, mismatched versions, HTTP 429 and Retry-After. Permission-dependent persistence was tested with original text. |
| Transport | A private Windows SMTC publisher received Play, Pause, Next, Previous and seek to 12 s. The separate recorded interaction received Play, Pause, seek to 34 s, Next, Previous, Play and Pause. The app buttons and seek command path were exercised. No protected stream was recorded. |
| Sound | A synthetic FFT and silence test processed one second of input in 13.49 ms of compute. An actual low-level output tone produced live WASAPI loopback activity with RMS 0.01882. The value includes other audio on the output. A block at 48 kHz spans 42.7 ms. Device-to-display latency remains unmeasured. |
| Windows | Real overlay click-through and no activation, player-only routing, maximized versus borderless HWND bounds, ambient entry, simulated lock and suspend, idle predicate, negative coordinates and portrait geometry. Another app held foreground during the final regression so automatic suppression against that foreground was skipped. |
| Recovery | Preference save, 0.9 mode migration, invalid values and fallback backup passed. An accelerated churn run changed tracks, scenes and light modes over 120 one-second intervals. Sampled handles moved from 780 to 792 and ranged from 775 to 804. Working set rose from 159 to 199 MiB and fluctuated after warm-up. This does not establish long-term stability. |

## Timing evidence

Balanced mode, normal animation, controlled playback, no video encoder running. The review driver sampled CompositionTarget.Rendering and process counters in short windows of 3.2–6.5 seconds. CPU is normalized over the machine. The desktop scenario includes the expanded player and a full-monitor transparent overlay.

| Scenario | callbacks | p50 ms | p95 ms | p99 ms | CPU | working MiB | dispatcher KiB/s |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Paused compact 454 × 732 | 206 | 15.53 | 16.21 | 16.58 | 0.31% | 167 | 153 |
| Desktop overlay | 495 | 7.06 | 24.57 | 31.27 | 0.49% | 165 | 209 |
| Cinema + Aurora 1920 × 1080 | 631 | 7.07 | 25.75 | 28.75 | 0.55% | 166 | 207 |
| Theatre 1920 × 1080 | 464 | 7.02 | 25.48 | 29.03 | 0.42% | 177 | 386 |

The busiest process GPU engine per counter sample averaged 1.40% and peaked at 3.05% across 14 samples. This excludes DWM and is not board-wide utilization. Measurements preceded the last keyboard-focus adjustment and whitespace formatting. The separate release smoke run used the final shipped file.

The initial full-surface shader run measured cinema p95 27.19 ms. A timer trial measured 25.45 ms and the first scissored perimeter run 23.23 ms. The later 25.75 ms result demonstrates variability. The previous 0.9 report recorded 24.37 ms in its own workload. **A consistent 16.67 ms p95 was not achieved.** Callbacks are distinct from actual presented frames. ETW present analysis remains open.

| WPF RenderTargetBitmap, 12 samples | median ms | maximum ms |
| --- | ---: | ---: |
| 1920 × 1080 | 85.92 | 104.63 |
| 2560 × 1440 | 160.32 | 165.59 |
| 3840 × 2160 | 345.04 | 357.02 |

These are synchronous offscreen raster costs for the cinema scene. They do not measure physical 1440p or 4K presentation. Do not extrapolate live display FPS from them.

## Visual review

The review index groups real release captures, controlled studies, original lyric text in ten styles, nine lighting modes, exposed desktop alpha and a Windows screen capture of the overlay above the full-screen player. The independent foreground was covered by RESONANCE for privacy. The Windows watermark on the desktop composite belongs to the host. Native PNGs use PrintWindow or WPF's rendered visual tree at its layout size. Exposure studies are neutral fields at 125% render scale. No display scaling setting was changed. The internal artwork inputs for controlled Tame Impala shots are regions of earlier Spotify captures. They are neither native high-resolution art nor replacement art. The release includes no sample music or covers.

Inspected player and settings captures, lyric layouts, long and missing text, controls, actual album crop, clock, overlay and recording frame samples. Adjusted cinema centering, elapsed time alignment, framing controls, orbit spacing, clock contrast and the maximized-window test. Limits still visible include softness in enlarged thumbnails, a very subtle meteor on black at reduced video size, short source labels that ellipsize, and occasional motion unevenness. The controls use native OS file pickers. A pixel-by-pixel examination of every recording frame was not performed.

Seven application-only MP4s are encoded at 60 fps with no audio. Capture calls ranged from 51.89 to 60.04 reads/s. Late samples can hold frames and repeated reads may contain identical pixels. Films 01–05 use controlled media inputs. Film 03 uses synthesized blocks through the analyzer. Film 04 shows the transparent overlay isolated against black. Film 06 is the private Windows publisher. Film 07 shows the extracted shipping EXE. The Evidence folder contains raw reports, frame counts and capture cadence. For follow-up see KNOWN_LIMITATIONS.md.
