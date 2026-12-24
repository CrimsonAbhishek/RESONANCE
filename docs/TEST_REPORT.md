# 0.13.2 · Persistent captions

Windows production builds, isolated Brave YouTube CC. Under fullscreen coverage 0.13.1 sometimes stopped receiving changing accessibility text during playback. Other intervals continued. Rounded HWND boundary restored changing samples in a stalled session. This is evidence for an occlusion-related upstream stall, not proof of a specific Chromium internal mechanism.

0.13.2 English auto-CC, same playing session, no reconnection. Matching distinct nonempty readings in Brave and WPF VerseView including first observation per interval: windowed 4, RESONANCE fullscreen 6, Ambient 7, windowed again 3. Fullscreen and Ambient covered the browser. Also observed Hindi Tu Hai Ki Nahi in fullscreen. Pause, forward/backward seek, play and CC off/on succeeded. Private comparison clip includes a changing baseline interval, not the intermittent freeze. Different language selections. No public media.

43 headless checks including Spotify metadata and LRCLIB duplicate/rejection. No active Spotify session for live regression. Live LRCLIB fallback was verified previously on 0.13.1 only. Video switching involved separate test windows and a player restart, not a continuous same-tab test.

# 0.13.1 · CaptionSync

Production Windows tests with isolated Brave and portable profiles. Tu Hai Ki Nahi (61floBUAiTY) showed Hindi CC despite an unreliable unavailable button label. Observed mirroring in a regular tab and fullscreen, a gap and CC off. Ehsaas (C3njz8sf4aM) showed timed LRCLIB fallback with CC off. Exact audio alignment of fallback versions remains unverified.

English auto-generated speech CC and Hindi auto-translation rendered. Pause, forward and backward seeks, resume, video changes and minimizing were exercised. One English CC change to first visible response measured about 167 ms (two frames in sequential 12 fps window captures, approximate). Private silent recordings excluded. Spotify playback and title matched and paused position was restored.

43 deterministic checks. Native messaging relay displayed controlled protocol input. Extension installation and end-to-end browser messaging, Chrome, Edge, inactive tabs and a confirmed captionless playing video remain unverified.

# 0.13.0 · Universal Sync

38 headless checks and 133 Windows regression PASS lines. Browser matching and edition checks use controlled metadata. The real Chrome media session test used a local HTML page playing original audio. No live YouTube, YouTube Music, Spotify network lookup or OAuth test. Spotify metadata regression, clock rates and reverse seeks were tested locally.

Isolated production checks during development showed WebVTT overlap, Unicode, moving backgrounds and live local-file English transcription through process loopback. Used the upstream whisper.cpp JFK sample, not a newly recorded speaker. CPU archive and Tiny model downloaded and SHA-256 checked separately, then staged in the isolated profile. In-app download UI, CUDA, Hindi speech and translation not verified.

# 0.12.6 · Production playback

Code 186e755. Windows client animation was off. Saved profiles differed on Reduce and the live primary profile had Reduce=false, Flow=.84, Motion=false and Fill=false. The legacy no-fill path forced static Gallery. Motion controls the cover only. REVIEW forced motion on. An untimed Spotify result also reproduced static reading text. No evidence that one switch caused every instance. Cinema now ignores legacy framing switches. M changes only app motion. Untimed lyrics stay readable without fabricated cues.

Normal production launches connected to Spotify, including after restart. To avoid changing the active window, uninterrupted private 30-second captures used identical production binaries with portable copies of normal settings and the selected presentation. Verified moving Cinema, more than five natural synced line changes, and wide Theatre. Separate production local playback used original MP3 and sidecar cues. Windows session controls confirmed pause, seek back five seconds, restore and resume. No physical FPS measurement. Private captures are excluded from distribution.

Windows regression and 26 headless checks passed. Motion passed on retry (33 PASS lines). First idle run detected moving pixels but controls still visible. Windows CI passed for the code commit.

# 0.12.5 · Cinematic lyric motion

All eleven styles and Automatic Director use playback-timed phrase motion. The Windows motion check sampled 864 WPF frames with original fixture lyrics, including cue transitions, and compared pixels after seeking and pausing. No live Spotify test in this pass.

# 0.12.4 · Fullscreen motion hotfix

The shader surface drifts independently in fullscreen and Ambient. Active lyric phrases ease across the cue duration. The Windows motion fixture verified movement after controls hid, paused text, motion without lyrics or audio input and the reduced-motion hold.

# 0.12.3 · Background and Spotify lyrics hotfix

The existing Canvas shaders now move and diffuse independently of audio analysis. Incomplete session tags refresh sooner. LRCLIB handles featured credits, narrowly matched release differences and bounded retry delays. Plain text stays untimed.

Windows checks passed with 26 offline assertions and 133 regression PASS lines. The explicit Review.ps1 hotfix mode queries LRCLIB for the active Spotify session and samples the rendered Canvas. Live playback returned 30 plain lines on one track and 37 timed lines on another. All five directions moved with audio response disabled. The following notes cover the earlier baseline.

# Director’s Cut 0.12.2 · Windows verification

The starting tree was clean. The checked-out branch, origin and PR #1 matched 272fac8d7b041d7df529ed1e55dbb3b514fc911b. The previous suite logged 14 offline checks and 134 regression PASS lines. Local checkpoint checkpoint/0.12.1-before-directors-cut preserves that revision. This update continues on polaris/0.12.0. The versioned release remains subject to visual approval.

## What ran

The final scheduler received separate offline, regression, native, probe, process isolation and timing reruns. The visual gallery and live Audius checks use the preceding executable code, before the final scheduler adjustment.

| Workload | Evidence on the test desktop |
| --- | --- |
| Check.ps1 | 23 offline assertions, including focal cropping, simulated 125% and 150% geometry, multilingual motifs, tempo tags, offsets and enhanced time round trips |
| Review.ps1 tests | 133 PASS lines. Foreground suppression skipped while an unrelated window held focus. The suite exercises consent migration, offline reads, corrupt data, playback commands, refresh races and scan cancellation. |
| native | 34 PASS lines with original local fixtures and no Windows media session at test start. MP3, WAV, AAC, FLAC and M4A clocks, APIC, FLAC picture and covr, sidecar LRC, seek, repeat, source cancellation, missing and damaged files, bookmark and queue changes. |
| probe | 17 PASS lines. A held provider request reproduced a timeout bug with the earlier one-shot watchdog. Repeated Pause survives an expired interval. Repeated Play resumes timeout monitoring. Delayed errors and results cannot resurrect a revoked stream. Moving an entry while reconnecting preserves selection. Eight capture shutdowns exercised cancellation during activation and operation. |
| tour122 | 20 PASS lines. The running review build used synthetic audio, original covers and an original six-cue text. Studio stamp, undo, redo, private save, reload, repeat motif, pause and backward seek exercised the native player. |
| isolation | A separate-process tone gave 0.116554 peak sampled RMS on the Windows mix and 0.000016 on process capture. Native playback gave 0.007340. This checks one device configuration. |
| stream | 15 PASS lines. An eligible 20.2-second Audius recording completed through the Windows engine. Search, paging, related results, artist and album access, mixed queue, pause, resume, revocation and visual restrictions passed. No streaming fixture enters the archive. |

The native clock passed 450 ms at the 610 ms observation. Five rapid switches reached the last playing track with artwork in 104 ms. These are observations from the harness, not speaker-output latency. The 25,000-entry synthetic migration and backup took 186 ms and an artist filter took 2.98 ms. The 20,000-path check took 118 ms with four dispatcher ticks. These workloads do not represent 25,000 distinct file decodes.

The monitor test observed creation, rename, stamp change, loss, return and removal from the index. Playlists, favourites and queue references followed the observed rename. The source remained on disk after forgetting it and the watcher respected that exclusion. No real drive was unplugged.

One identified MusicBrainz query returned HTTP 503 with Retry-After 1. No further live requests were made to that endpoint. A verified live Cover Art Archive upgrade remains open.

## Artwork and motion review

[Chromatic](polaris122/Chromatic.png) · [Director](polaris122/Director-3.png) · [Studio](polaris122/Studio.png) · [Inspector](polaris122/Inspector.png) · [Albums](polaris122/Albums.png)

The automatic Cinema test kept 300, 640 and 1200 pixel square artwork framed at 1920 × 1080. A 3200 × 1800 original qualified for full bleed. Ambient switched to Canvas on a 300 px replacement. Theatre protected the smaller cover. The inspection pass found clipping in the Studio capture, a misleading empty folder heading and weak contrast behind the clock. The updated capture includes the outer surface, Studio wraps long editable lines, the heading follows missing status and a localized scrim protects clock contrast.

The private gallery includes 30 PNGs from WPF surfaces and nine silent MP4 window captures. Sampled stills and sequences were inspected, including consecutive Director frames. Capture reads ranged from 43.87 to 60.11 per second. Encoding at 60 fps can repeat frames. The isolated overlay video uses black for transparency. None of these counts measures physical frame delivery.

## Scene scheduling

Windows WPF tier 2, one display, approximately 144 Hz. The harness times accepted intervals in milliseconds using a monotonic clock. Balanced scenes have a 16.67 ms p95 target. Active tests use the same fixture cover and controlled playback clock. The first two 0.12.2 runs overlapped a separate playback endurance process. The control reran the preserved 0.12.1 review binary during that load, without the GPU counter sampler.

| Accepted interval p95 | Prior baseline | 0.12.1 control | 0.12.2 concurrent A | Concurrent B | Before recovery, alone |
| --- | ---: | ---: | ---: | ---: | ---: |
| Compact active | 14.13 | 21.63 | 19.66 | 29.09 | 14.49 |
| Theatre | 14.18 | 13.99 | 14.50 | 14.54 | 14.35 |
| Cinema | 14.21 | 14.74 | 14.25 | 14.49 | 20.55 |
| Desktop edges | 15.33 | 15.13 | 15.26 | 15.25 | 16.87 |

Compact missed the target during concurrent testing. In run B the raw WPF callback interval itself reached 24.37 ms p95. The older control also missed the target. The measurements do not establish a single cause. Theatre dispatcher allocation in the two concurrent tests was 794 and 783 KiB/s compared with 908 KiB/s at baseline. The profiler reports scheduling and desktop-wide DWM counters. PresentMon was unavailable. No per-window physical FPS claim is made.

The first early-admission change still left Theatre at 20.64 ms. The final balanced scheduler accepts a useful early callback after 8.33 ms and temporarily targets 120 updates/s for one second after a missed interval. Idle and performance modes keep their caps. The workload, shader and resolution stayed the same.

| Final p95 in ms | Run A | Run B | Run B CPU | Run B working MiB |
| --- | ---: | ---: | ---: | ---: |
| Compact active | 14.45 | 14.31 | 1.47% | 144 |
| Theatre | 14.10 | 14.23 | 2.04% | 168 |
| Cinema | 14.16 | 14.24 | 0.91% | 161 |
| Desktop edges | 15.62 | 15.03 | 1.99% | 168 |
| Full Living Canvas | 14.25 | 14.31 | 1.29% | 154 |

Both final standalone runs met the active scheduling target. Concurrent stress was not repeated with the final scheduler. Theatre dispatcher allocation was 1038 and 867 KiB/s respectively. Skipping settled transforms reduced repeated writes, but higher update frequency can increase total allocation. In run B, 25 samples of the busiest GPU engine for this process averaged 11.82% with a 25.68% maximum. Offscreen WPF p50 was 191.85 ms at 1080p, 330.26 at 1440p and 749.42 at 4K. Those software renders do not measure live refresh.

## Endurance

The uninterrupted 1,800-second run used the playback implementation later committed in c0021fc before subsequent monitoring, reconnect and scene scheduling changes. A private profile looped original MP3, FLAC and M4A fixtures. It observed 115 playback revisions and 19 source switches, ending in playback. Some intervals overlapped other isolated checks. No external application was closed. An earlier interrupted run at 1208 s was excluded.

| Process sample | First at 6 s | Observed range | End at 1800 s |
| --- | ---: | ---: | ---: |
| Handles | 1167 | 1165–1251 | 1209 |
| Private MiB | 118 | 109–139 | 117 |
| Working set MiB | 188 | 188–228 | 206 |

CPU averaged 0.05% normalized over all logical processors by the end. This low-volume playback test does not establish leak freedom, overnight reliability or fullscreen GPU performance. Repeat with `./scripts/Review.ps1 endurance -Minutes 480` for eight hours.

## Packaging and boundaries

The executable-code checkpoint c8c2387 was published locally and extracted into a fresh writable folder. The window appeared in 4251 ms, sampled at 155.4 MiB working set, and exited normally. UI Automation invoked play on the portable executable. The clock advanced from 1.840 to 2.925 s and stayed at 2.982 s across two paused samples. The final documentation build receives a separate clean-extraction check recorded on PR #1.

Hosted Windows validation is separate from interactive desktop results. See [PR #1](https://github.com/CrimsonAbhishek/RESONANCE/pull/1) for exact head and workflow status. Physical mixed DPI, monitor and device hot-plug, sleep, lock, network cable interruption and overnight stability remain unverified. Studio export formatting was checked in memory. The native Save As dialog was not driven automatically.
