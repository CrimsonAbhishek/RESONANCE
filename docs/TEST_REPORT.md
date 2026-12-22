# Polaris 0.12.1 · Windows verification

The starting point was d8905efc4ee6c26f8bc0f7056ff065347d5cb993 on polaris/0.12.0. Local HEAD, the remote branch and PR #1 agreed. The initial working tree was clean. The prior regression run logged 128 PASS lines. The local checkpoint and all earlier portable releases remain separate.

## Verification scope

One Windows 11 x64 desktop, WPF tier 2, 1920 × 1080 at about 144 Hz. Release and Review builds used .NET SDK 10.0.405. Locked restore with a direct and transitive audit succeeded. NuGet reported no known vulnerable dependencies at check time. Checks include completion markers in their line counts.

| Suite | Evidence |
| --- | --- |
| scripts/Check.ps1 | 14 deterministic checks. No interactive desktop, network stream or audio device required by the assertions. |
| Review.ps1 tests | 134 PASS lines. Private Windows media publisher, command ordering, timing, track changes, seek, lyric/cover cancellation, offline and corrupt storage, rate limits, overlay interaction, source guards and library tests. |
| Review.ps1 native | 34 PASS lines. Native clock and sidecar LRC without an external player dependency. Real MP3, WAV, AAC, FLAC and M4A fixture playback, manual and embedded images, pause, resume, seek, history, automatic next, rapid changes and restart bookmark. Corrupt and missing files failed safely. |
| Review.ps1 stream | 15 PASS lines in a live run. Identified public track J55W3vk by exact ID. Windows reported a 20.2-second duration, playback through completion and seek capability. A 480-pixel cover arrived. Artist results, another page, related tracks and a public album with track contents were returned. |
| Review.ps1 isolation | Separate-process test sound registered 0.045221 peak sampled RMS in the Windows mix and 0.000016 in the isolated meter. Local playback then registered 0.007339 in the isolated meter. Neither test writes audio samples to disk. |
| Review.ps1 tour121 | Six PASS lines. Local playback and all four source sizes were checked in a real fullscreen window. |

### Playback and fault handling

- A second live queue advanced automatically from a local file to Audius. The stream paused, resumed and skipped forward to local playback. Previous followed by Disconnect cancelled resolution and retained two local slots. The online guard disabled analysis and lyrics. Remote seeking capability was reported, but seek accuracy was not measured.
- Test-only failures injected at resolution exercised network loss and changed access. No physical adapter interruption or regional denial was induced. The mid-play network recovery branch was not proved against an actual outage. Provider metadata and availability can change.
- Explicit commands now short-circuit when already satisfied. A real private SMTC publisher received Play, Pause, Play, Pause, Next, Previous and seek to 12 seconds from a sequence containing repeated explicit commands and two toggles. The first repeated-command test failed before this correction.
- A scan with 20,000 repeated paths took 125 ms with four dispatcher ticks. Migration with backup took 226 ms on 25,000 synthetic records and an artist filter took 3.00 ms. This does not measure indexing 25,000 distinct audio files. Duplicate slots, reorder, original shuffle order, repeat decisions, removal, missing files, relocation, backup recovery, migration and cancellation at close passed.
- In the final local fixture run the first sample past 450 ms occurred 711 ms after starting, and five quick changes reached final playback with the intended cover after 106 ms. These include polling latency.
- A 390-second run with the candidate playback engine passed with 22 observed track starts, before the final artwork and navigation polish. At 6, 66, 126, 186, 246, 306, 366 and 390 seconds, handles were 1186, 1192, 1214, 1219, 1196, 1218, 1240 and 1221. Private memory was 115, 126, 147, 129, 144, 127, 137 and 149 MiB. Working set ranged from 195 to 233 MiB. Some tests overlapped. The increase warrants a longer isolated trace.

### Artwork, lyrics and recordings

The controlled MusicBrainz request returned HTTP 503 and Retry-After 2. The response described a busy server. No live artwork upgrade is claimed. Controlled responses verified larger archive covers, rejected wrong artwork and mismatched editions and preserved an override on late response. LRCLIB tests used fixtures, not a fresh live song match.

The [300](polaris121/Cinema-300.png), [640](polaris121/Cinema-640.png) and [1200](polaris121/Cinema-1200.png) pixel square originals stayed framed on Living Cinema. The [3200 × 1800](polaris121/Cinema-3200.png) original filled the viewport. [Gallery](polaris121/Gallery.png) keeps the entire rectangle. These are original generated graphic studies rasterized at those sizes. The 3200 image is a separate manual selection, not an enhanced thumbnail.

[Library](polaris121/Home.png) · [Artists](polaris121/Artists.png) · [Narrow layout](polaris121/Narrow.png) · [Compact](polaris121/Compact.png) · [Lyric Theatre](polaris121/Theatre.png) · [Audio settings](polaris121/Isolation.png)

Inspected application renders and window recordings. Corrected transport text bounds, artist count grammar and wide-cover framing on artist tiles. Line-based speech remains line timed. Direction checks include Urdu and Arabic. Phrase tests include Hindi, Punjabi, Arabic, English, Japanese and combining marks. No native-speaker review is claimed.

Stills use WPF rendering at the window content size. Local MP4s use isolated Windows window reads, silent H.264 at a nominal 60 frames/s with repeated samples. The lighting recording isolates the transparent layer against black. It excludes the owner's desktop. Third-party discovery images and recordings stay outside the source and portable archives.

## Performance

Final performance run with elapsed-time review scenes, a local test cover and synthetic playback timing. p95 is the interval between accepted WPF scene updates. Balanced active target ≤16.67 ms. The older compact baseline did not use an identical active sample. Review mode suppresses normal external polling. Neither the callback count nor the DWM desktop counter measures per-window displayed FPS. PresentMon was unavailable.

| Scene | Accepted p95 ms | Callback p95 ms | Process CPU % | Working MiB |
| --- | ---: | ---: | ---: | ---: |
| Compact active | 14.16 | 7.29 | 1.03 | 149 |
| Signature balanced | 14.77 | 12.95 | 1.10 | 151 |
| Signature quality | 7.29 | 7.30 | 0.71 | 151 |
| Desktop overlay with expanded window | 14.63 | 14.45 | 2.00 | 171 |
| Full Living Canvas | 14.13 | 7.31 | 1.08 | 164 |
| Cinema with Aurora | 14.14 | 7.33 | 1.63 | 168 |
| Lyric Theatre | 14.13 | 7.27 | 1.97 | 175 |

All measured active balanced scenes met the interval target in this short run. The paused compact startup sample was 14.23 ms. An earlier paused run reached 34.70 ms as the idle limiter engaged. The active target excludes idle. The busiest sampled GPU engine for the process averaged 13.59% with a 25.52% maximum across 34 samples, not total GPU usage. Dispatcher allocation was 294 KiB/s in active Compact and 974 KiB/s in Theatre. Offscreen CPU-side WPF snapshots took a median 184.12, 324.76 and 739.19 ms at 1080p, 1440p and 2160p respectively. These are expensive captures, not higher-resolution hardware playback measurements.

## Distribution

A fresh ZIP extraction matched the executable checksum. An isolated --portable launch created its window in 2921 ms, sampled 149.4 MiB working set and 0.039% process CPU over five seconds, then exited with code 0. Windows UI Automation invoked the actual Play button with a private synthetic profile. Its position advanced from 1.819 to 2.917 s and stayed at 2.962 s while paused. No user profile or private fixture is bundled.

CI has a separate read-only Windows workflow. Interactive results above are local. Check PR #1 for hosted run status. CodeRabbit provided no substantive review on the inspected PR. Physical display hot-plug, mixed DPI, exclusive fullscreen, device changes, sleep, lock, long-term stability and verified per-window presentation remain open. See [known limitations](KNOWN_LIMITATIONS.md).
