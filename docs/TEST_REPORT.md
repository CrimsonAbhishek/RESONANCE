# Verification · RESONANCE Symphony 0.11.0

Windows 11 x64 build 26200, Windows Desktop 10.0.16, SDK 10.0.405, WPF tier 2, one 1920 × 1080 display. The baseline was preserved before implementation. Runs took place on the development PC at different times and with ordinary background activity. Review code uses isolated preferences. See the raw Evidence directory in the private review for exact samples.

## Functional coverage

- The 0.10 baseline suite passed. The expanded run produced **113 PASS lines** including the completion marker. Assertions cover busy metadata and ordered commands, duplicate sources, cancellation, stale metadata, clock discontinuities, identical titles, elapsed-time correction, corrupted settings, profile migration, consent, negative coordinates, loopback decoding, FFT, silence, typed cue transitions, seeking, pause and keyboard focus. A failure aborts the test. The count includes separate parameterized cases.
- A private Windows SMTC publisher received Play, Pause, Next, Previous and seek to 12 seconds in regression. The separate transport film used a seek to 34 seconds and verified all seven callbacks. Spotify exposed 300 × 300 art at baseline and in development. A different session was available during the final run. No user-player command or Spotify-specific transport claim is derived from the fixture.
- Live LRCLIB returned 72 lines for One More Hour and 38 for Loser with controlled artist, album, duration and title. Actual third-party lyrics are excluded. Injected transports exercised disconnection, cancellation, 429 backoff, no-store, alternate versions and rejected late results. Imports survived eviction of managed entries and cache clearing. Word tests cover offsets, fragments, rests, punctuation, repeated timestamps, Unicode combining marks and simultaneous translations.
- Real cover searches for the same two tracks timed out at MusicBrainz and preserved the local cover. A separate identified metadata query returned HTTP 503 with Retry-After. The final provider allows a longer search timeout and manual retry. Final requests timed out for One More Hour and returned a busy response for Loser. A controlled two-stage HTTP test verified a 36 → 512 px matching upgrade, release provenance, no-store and that the developer contact stays off image requests. Mismatched pictures, deluxe editions, invalid data and disallowed redirects were rejected. Live successful end-to-end artwork delivery remains unconfirmed in this candidate.
- Real WASAPI loopback reported 48 kHz, 8 channels, 32-bit floating point and a live meter during a quiet test tone. Other Windows sounds can contribute. Synthetic analysis of one second at 48 kHz took 10.79 ms in one run. The 5 ms envelope and 21.33 ms FFT hop at 48 kHz are algorithmic intervals. No physical audio-to-photon delay was measured.
- Overlay styles, hit testing and no focus transfer passed. Maximized and borderless bounds were exercised on the physical display. The other app held foreground during the suppression assertion, so the foreground-dependent branch was skipped. Negative monitor geometry and session lock, suspend and recovery are simulated. Real power transitions and monitor hot-plug remain open.
- A 120-second controlled churn run alternated tracks, presentation, typography and edge modes. Start/end handles were 786/798. Working set moved from 162 to 204 MiB with a sampled peak of 215. Private memory ranged from 101 to 279 MiB and ended at 197. Sampled managed memory reached 18 MiB. Later samples fell below earlier peaks. This is a short exercise, insufficient for an overnight leak claim. The final scheduling adjustment followed this run.

## Frame pacing

Times below are milliseconds. CPU is process time divided by elapsed time and logical processor count. Allocations cover the dispatcher thread. A callback is one WPF Rendering notification. An accepted interval is the spacing of scene work after gating. Both differ from actual display presents. The independent overlay rate limiter can reduce edge updates further.

| Scene | Callback p50 / p95 / p99 | Accepted p50 / p95 | CPU | Working MiB | KiB/s |
| --- | --- | --- | --- | --- | --- |
| Compact paused | 6.96 / 7.53 / 12.96 | 13.88 / 14.53 | 1.04% | 164 | 222 |
| Signature balanced | 6.95 / 7.42 / 7.86 | 13.90 / 14.47 | 0.80% | 170 | 285 |
| Signature quality | 6.96 / 7.49 / 18.88 | 6.95 / 7.50 | 0.99% | 165 | 311 |
| Desktop overlay | 6.87 / 11.17 / 14.92 | 13.98 / 19.62 | 2.02% | 187 | 269 |
| Full Living Canvas | 6.94 / 7.52 / 7.88 | 13.89 / 14.54 | 1.10% | 170 | 296 |
| Cinema + Aurora | 6.96 / 7.44 / 7.82 | 13.90 / 14.47 | 0.87% | 171 | 259 |
| Lyric Theatre | 6.95 / 7.47 / 7.70 | 13.89 / 14.39 | 1.87% | 187 | 722 |

Baseline compact, overlay, cinema and theatre callback p95 values were 16.53, 22.96, 25.62 and 25.08 ms respectively. The expanded composition changed materially. The closer A/B is the alternating 1220 × 810 canvas trial in clocks.txt. WPF native motion gave 7.52 and 7.46 ms p95 compared with 25.26 and 25.70 for dual timing and 30.45 and 28.48 for the initial unified callback. The release uses a single render subscription and a scoped native scrim animation. One generation-zero collection occurred during the final theatre sample. The 16.67 ms target remains open for the desktop overlay.

DwmGetCompositionTimingInfo reported a desktop ratio near 144 Hz and zero late-counter delta in these short intervals. Windows GPU Engine sampling took the highest percentage of any engine for this process per sample. Across 21 samples that value averaged 13.94%, maximum 26.99%. It is neither total GPU usage nor a per-effect GPU timing. No PresentMon trace or exclusive physical display measurement was taken.

Offscreen WPF raster p50 for 12 samples was 90.87 ms at 1920 × 1080, 162.03 ms at 2560 × 1440 and 363.55 ms at 3840 × 2160. These are bitmap export costs. Only the first resolution was available for real fullscreen measurement.

## Visual evidence

The review includes native WPF renders, separate PrintWindow captures and a desktop composite of the player and transparent overlay. Actual album inputs include artwork cropped from earlier session captures. Exposure studies use controlled light and dark fields at a 125% render scale. The gallery also covers manual colours, monochrome, film, split and ambient modes, seven presets, narrow 380 × 610, 770 × 530 and 900 × 540 windows, missing states and long lines. The multilingual sequence covers Hindi, Punjabi, Arabic, Japanese and French with combining marks. Captures are SDR. Physical display scaling and native HDR remain untested.

Review passes corrected the word underline on paused layout, clipping on large time labels, a lingering editorial panel, overlapping transition fragments, preference rail height and preset wrapping. Invalid minimized window captures were replaced after verifying actual dimensions. Consecutive film frames were inspected for timing, alignment, reading order and colour continuity. The MP4s are silent 60 fps files recorded from actual window handles. The recorder holds frames when it cannot keep up. Its capture rate does not measure unique rendered frames.

## Clean-folder release

The portable archive was extracted twice to new directories with a fresh runtime extraction base. A second process supplied a Windows media session containing a 357 px crop from an earlier Spotify screenshot and controlled timeline. The unchanged shipping executable consumed that session with --portable. Provider flags were off. Window availability measured 799 ms and 2025 ms, including polling and potential native extraction. Neither observation guarantees a typical cold-start time. The second paused, animated sample used 157.65 MiB working set and 1.02% normalized process CPU over five seconds. Both closed with exit code 0. A capture selecting a tooltip was discarded. The repeat targeted the named player. This validates a clean directory on the development computer.

The project compiled without the review-only input files in production. NuGet locked restoration and the transitive vulnerability query against nuget.org succeeded with no known affected packages reported. This covers that feed at audit time. Runtime, fonts, platform notices and asset ownership are listed in THIRD_PARTY_NOTICES.md.

Eight films decoded through their final frames, totaling 136 seconds and 8,160 encoded frames. Recorder cadence is included alongside the videos. 01–05 and 08 use controlled playheads and earlier cover crops, 03 injects synthetic analysis input, 04 captures the overlay over black, 06 uses the private Windows publisher, and 07 shows the extracted release.
