# 0.13.2 · Persistent captions

Small rounded browser-follow window boundary, bounded accessibility recovery, stale caption expiry and shared Ambient visibility setting.

# 0.13.1 · CaptionSync

Opt-in visible YouTube CC, optional HTML5 native messaging, short live transitions and duplicate cue-sheet handling.

# 0.13.0 · Universal Sync

Browser-aware song matching, a shared timestamped caption timeline with local language tracks, and optional local-file transcription. Four presentation modes and existing lyric styles remain available.

# 0.12.6 · Playback motion

Cinema automatically frames artwork over a live field. M toggles motion within RESONANCE. Timed lines lift through cue changes, and untimed lyrics are identified as reading text.

# 0.12.5 · Cinematic lyric motion

All eleven styles and Automatic Director use playback-timed phrase motion. The Windows motion check sampled 864 WPF frames with original fixture lyrics, including cue transitions, and compared pixels after seeking and pausing. No live Spotify test in this pass.

# 0.12.4 · Fullscreen motion hotfix

The shader surface drifts independently in fullscreen and Ambient. Active lyric phrases ease across the cue duration. The Windows motion fixture verified movement after controls hid, paused text, motion without lyrics or audio input and the reduced-motion hold.

# 0.12.3 · Background and Spotify lyrics hotfix

The existing Canvas shaders now move and diffuse independently of audio analysis. Incomplete session tags refresh sooner. LRCLIB handles featured credits, narrowly matched release differences and bounded retry delays. Plain text stays untimed.

Windows checks passed with 26 offline assertions and 133 regression PASS lines. The explicit Review.ps1 hotfix mode queries LRCLIB for the active Spotify session and samples the rendered Canvas. Live playback returned 30 plain lines on one track and 37 timed lines on another. All five directions moved with audio response disabled. The following notes cover the earlier baseline.

# 0.12.2 · Director’s Cut review candidate

- Physical-pixel artwork checks across player modes. Inspect provenance, dimensions and crop focus before changing framing.
- Four new Living Canvas shaders and a repeatable Automatic Director choreography option. Eleven manual styles remain.
- Private Lyric Studio with LRC import, native-clock stamping, cue adjustments, preview, undo, redo and export.
- Optional live folder monitoring with stable song IDs for observed renames and recovery of missing files.
- Improved transport intent through opening and buffering, stalled-stream handling, stale callback rejection and capture shutdown.
- Expanded offline, fault, native and visual checks. No new runtime dependency.

# 0.12.1 · Polaris review candidate

- Automatic Cinema now checks physical display size and cropping. Gallery keeps the full sleeve. Living Cinema limits enlargement. Large override decodes run one at a time off the dispatcher.
- Browse Audius songs, artists, public albums and related tracks. Load additional results, disconnect on demand and mix public streams with local files in a session.
- Local visuals default to Windows process loopback where supported. Select Windows mix explicitly if needed. External sessions still use the mix.
- Improved library navigation, cover handling, editorial timing, Canvas motion and active frame pacing. Corrected source-label clipping and separated play and pause from toggles.
- Added Windows CI, offline assertions and interactive coverage of cancellation, recovery, stream consent, artwork quality and native isolation.

# 0.12.0 · Polaris candidate

- Added a searchable music workspace, album and artist browsing, favourites, playlists, recent history, saved folders and a persistent local queue.
- Added opt-in Audius discovery with native playback for eligible recordings, track attribution and session-only stream entries.
- Added stable queue identities, original-order restoration, native volume, optional resume and cancellable indexing.
- Added structured artwork readers, folder covers, sidecar LRC, supported embedded lyrics and track timing overrides. Refined Canvas response and phrase transition timing.
- Changed release scripts to use project version and removed private build identifiers. See [verification](docs/TEST_REPORT.md).

# 0.11.1 · Cinema Clarity and Independent Playback

Windows native local playback, searchable library, queue, automatic Cinema framing, album overrides and original-size archive requests. No new runtime dependencies.

# 0.11.0 · Symphony · Windows x64 release candidate

- Living Canvas combines a domain-warped shader, album-derived pigments, controlled audio response, independent flash reduction and a responsive signature player.
- Lyric Theatre adds a measured scene planner, mixed-script shaping, reversible real word cues, 11 treatments including Dimensional and a scrolling fallback.
- Optional MusicBrainz and Cover Art Archive discovery has separate consent. Incorrect or unavailable results leave original session art in place. Cover art stays in memory.
- Seven looks, 13 preference pages, clock positioning, type and art scale, backdrop selection and a local diagnostics summary.
- Session-bound command ordering, monotonic timeline interpolation, source expiry and lifecycle guards. Revised WASAPI format handling and overlapping spectral analysis.
- Versioned and backed-up preferences, explicit portable profile support, protected user imports and a bounded provider cache. Refer to KNOWN_LIMITATIONS for outstanding hardware, service and frame pacing checks.

# 0.10.0 · Renaissance · Windows x64 preview · 18 December 2026

- Four presentation modes, a centered floating deck, scalable vector transport and full-cover or cropped artwork.
- Display-aware decoding, local scrims, artwork crossfades, adaptive colors and optional motion.
- Automatic opt-in LRCLIB lookup with build-time identification, ranked matching, cancellation, rate limits and permission-gated offline saving. Improved LRC and enhanced LRC parsing.
- Ten measured lyric layouts, split view, timing correction and plain-text reading.
- A continuous perimeter shader with nine effects, separate core, bloom and diffusion, reactive analysis and independent desktop, ambient and player controls.
- Eleven restyled preference pages with previews, backup recovery and legacy migration. Legacy preferences remain intact.
- New SMTC, timing, storage, display and media regressions. See the test report for outstanding performance and hardware checks.

# 0.9.0 · Windows preview · 17 December 2026

First portable build with Windows session selection, compact and immersive layouts, WASAPI analysis, eight edge modes, local and timed lyrics, ten lyric treatments, ambient clock and display preferences. Includes an opt-in LRCLIB client requiring developer identification. Review KNOWN_LIMITATIONS.md before use. Unsigned. No automatic launch, update or repository publication.
