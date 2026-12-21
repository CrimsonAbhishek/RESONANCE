# Polaris 0.12.0 · verification

Local Windows 11 desktop, x64 .NET SDK 10.0.405, one 1920 × 1080 display, WPF tier 2. The prior public revision a72296a matched local HEAD, and the four published asset hashes matched. Baseline regression logged 113 PASS lines. The candidate restored in locked mode. NuGet reported no known vulnerable packages including transitives at check time.

## Functional evidence

- Final scripts/Review.ps1 tests and native runs logged 128 and 26 PASS lines respectively with no FAIL lines. Counts include completion markers. These are interactive Windows checks, not hosted CI.
- The local test skipped Windows session polling and verified an empty external source. It started Windows MediaPlayer directly. It did not force-close unrelated applications. MP3 pause, stable pause, seek, resume, previous, next and automatic advance passed. FLAC, WAV, AAC and M4A clocks advanced. Importing 12 tracks and then two repeated paths retained 12 entries. The run also verified browser source preservation, five rapid switches resolving to the intended song and 300-pixel image, and restart from an eight-second bookmark.
- Structured ID3 APIC, FLAC picture, MP4 covr and folder artwork passed. Same-stem LRC loaded without a request. The imported second cue appeared after seeking. Manual 3200 × 1800 fill and low-resolution Living Cinema passed. No invented cover detail. Provider, offline, corrupt cache, timing, rate-limit, migration and cancellation cases use deterministic tests. No new live LRCLIB match is claimed.
- The queue tests exercised persistent slot identity, duplicates, reorder, removal, original-order restoration, repeat decision logic, favourites, playlist rename, missing paths, relocation, forgetting without deleting, backup recovery and opt-in restore. Physical picker interaction, M3U exchange and every queue menu path were not separately automated.
- A live Audius search located track J55W3vk by exact ID, with public availability and streaming access. The artist filter returned 18 eligible tracks. WinRT reported 20.2 seconds and seek support. The initial proof received MediaEnded. The integrated player reached the final second and stopped at queue end. The 480-pixel image was displayed and no stream entry persisted. The separate stream harness logs three PASS lines. Trending also returned real results in the metadata probe. No key or account was needed. Paid content, live territory denial and disconnection during streaming were not exercised. The opt-in dialog was bypassed only by the explicitly invoked test harness. The search capture is private.
- MusicBrainz returned HTTP 503 on a controlled query with the project URL. TLS completed at 0.36 s and first byte arrived at 0.52 s. This does not identify the cause. No live artwork upgrade is claimed. Release matching and restricted hosts are covered by synthetic responses.

## Measurements

The 25,000-song synthetic array migration and backup took 174 ms. Artist filtering alone took 3.29 ms. A worker scanned 20,000 repeated path entries in 135 ms while six 16 ms dispatcher timer events fired. This is a duplicate stress case, not 20,000 unique tag reads. The first observed playback clock over 450 ms came at 807 ms. Five rapid opens through the final playing state with artwork took 109 ms including polling. Neither number is physical audio latency.

Accepted scene samples on the desktop overlay went from 20.00 ms p95 under nested timers to 15.46 ms p95 and 13.67 ms median with one gate and a 96 Hz balanced desktop cap. The latter 5.2 s run used 2.09% normalized process CPU and a 170 MiB working set. It logged 390 accepted updates and 398 WPF callbacks. The system-wide DWM sample reported 398 frames. This does not establish unique displayed frames or guarantee the target. The runs shared the machine with other tests. No PresentMon measurement. Twenty-three maximum-per-process GPU engine samples averaged 8.36% and peaked at 24.39%.

| Scene | Accepted p95 (ms) | Process CPU | Working set |
| --- | ---: | ---: | ---: |
| Compact paused | 20.62 | 1.84% | 144 MiB |
| Signature balanced | 15.00 | 1.26% | 153 MiB |
| Fullscreen Living Canvas | 14.58 | 1.16% | 159 MiB |
| Cinema and Aurora | 15.56 | 1.01% | 158 MiB |
| Lyric Theatre | 20.58 | 2.11% | 175 MiB |

Compact and Theatre still exceeded 16.67 ms at p95. Offscreen WPF bitmap render medians over 12 samples were 192.73, 344.45 and 780.12 ms for 1080p, 1440p and 4K. These are software capture costs, not live display measurements.

Two low-volume 330-second runs exercised 19 local track starts each. The initial sample went from 1,149 handles at six seconds to 1,233 at the end. After explicit WinRT handler removal, samples moved from 1,146 to 1,174 with a sampled peak of 1,184. Private memory started at 114 MiB, peaked in samples at 145 and ended at 123. Working set ended at 206 MiB. This second run tested the final playback engine before the sidebar and overlay timing edits. The sample is too short to rule out leaks.

## Visual review

[Home](polaris/Home.png), [albums](polaris/Albums.png), [artists](polaris/Artists.png), [songs](polaris/Songs.png), [playlists](polaris/Playlists.png), [queue](polaris/Queue.png), [narrow](polaris/Narrow.png), [Living Cinema](polaris/Living.png), [Cinema Fill](polaris/Fill.png) and [Lyric Theatre](polaris/Words.png) are real application-root PNG renders. They use original scripted fixtures. Reviewed the 1200 × 784 and 770 × 565 workspace, 1920 × 1080 player scenes and the private discovery view. Fixed clipped search text, shortened the narrow navigation label and corrected singular artist counts. Physical multi-monitor and mixed DPI transitions, sleep, lock, hardware unplug, overnight stability and continuous motion capture remain open. The stream and frame profile builds precede the final sidebar label edit. Local regression and native capture were rerun after it.

## Distribution

Local unsigned, self-contained x64 ZIP. Fresh extraction matched the executable checksum. The smoke run opened a window in 3534 ms and closed with code 0. Working set 159.24 MiB and CPU 0.36% during a short five-second sample. The release contains one executable plus 13 documentation, licence and checksum files. Binary identity check required the public GitHub URL and rejected the previous email. A second launch from the clean extraction with the synthetic portable profile used UI Automation to invoke Play and confirmed Tidal Study at 0:11 of 0:18. No release publication or merge is part of this test.
