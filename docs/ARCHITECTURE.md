# Polaris architecture

## Process and interaction

A .NET 10 single-file x64 desktop process owns WPF windows, the dispatcher and a Windows media manager. Player.xaml supplies control templates. Player.cs owns composition and dispatch, Deck.cs the command surfaces, Scenes.cs the arrangement and artwork, Settings.cs and Studio.cs the preference pages. Lifecycle.cs coordinates refresh, input, monitor placement and rendering. Review=true adds test-only partial class files. The shipping build has no fixture selector, capture helper, network test or demo content.

## Standalone player

Workspace.xaml and its two C# partials render virtualized song and tile rows, search, playlists, folders, a deck and discovery. A three-slot thumbnail gate and 72-entry local image cache bound preview work. Catalogue.cs stores schema-versioned JSON with temporary writes, replacement backups and a serial background writer. The prior library array migrates on first load. Songs have stable GUIDs, queue slots have independent IDs and a canonical list plus a playback sequence preserve duplicate entries. Folder enumeration and tag indexing run off the dispatcher with one reader and one batched index commit. Search is debounced. Library.cs owns Windows.Media.Playback.MediaPlayer, its session clock, loading generation and cancellation. Releasing a player detaches native handlers. Artwork and embedded text are read after playback is requested.

IOnlineMusic separates public browsing from stream resolution. Audius.cs checks listing flags, stream conditions, access, artist and exact track identity again before handing an HTTPS stream URI to the Windows engine. The provider handles geographic and rights enforcement. Only public ungated items are considered. No account credentials, offline audio storage or paid path. Search and image lanes serialize calls and honour Retry-After. Search starts from an explicit confirmation. Stream items are excluded from persisted queues. Artist and original links are available in the row menu.

## Windows media

Media.cs polls at 600 ms and listens for metadata changes. A 15-second metadata check also covers incomplete publisher notifications. Labels are bounded by Unicode scalars. PlaybackCatalog retains native session identity for simultaneous apps or tabs, with an app-level preference after restart. PlaybackPoll owns cancellable reads with a seven-second deadline. PlaybackCommands orders up to 12 commands per session with a three-second bound on each dispatch. Commands proceed during metadata reads. A new session invalidates the old queue. Seek checks version and time origin again immediately before submission.

PlaybackClock anchors a fresh timeline to monotonic time. It removes any nonzero start, clamps to known duration, handles pause/rate changes and ignores stale wall-clock corrections. A seek that reuses a timestamp gets a new anchor. Repeated metadata can advance the session revision when the timeline restarts. Providers and the UI retire work for earlier tracks and lifecycle generations.

## Media processing and providers

Windows thumbnails have a 12 MiB compressed limit, a 32 MP source limit, an aspect bound and a full-source foreground decode. Encoded hash and size allow reuse. Frozen bitmaps cross to worker tasks for the tone analysis and separable low-resolution diffusion. New art cancels obsolete workers and interrupts old crossfades. A source thumbnail is preserved for recovery.

ArtworkDiscovery and IArtworkProvider are independent of lyric lookup and have separate consent. ArchiveArtwork requests recording results from MusicBrainz, filters title, credits, duration within two seconds, album, official release status, track evidence, release group and editions. Competing groups fail closed. A missing release credit needs a matching track list and session art. Without an original, the release must be unique. Only a verified higher-resolution front cover is accepted. A 12 × 12 colour comparison rejects visually different replacements when the session supplied artwork. JPEG/PNG checks, 6 MiB input ceiling and square aspect tolerance precede display, with bounded original image decoding. HTTPS redirects must retain the release ID on an approved archive host, with a four-redirect limit. The application sends no developer contact to the image hosts.

Tags.cs parses bounded ID3, FLAC and MP4 containers and local folder artwork. Discovery consults duration-specific imports, legacy files, same-name sidecars, supported embedded text, permissioned copies and bounded memory before ILyricProvider. LRCLIB exact and search results are ranked by normalized title, ordered credits, album and duration. Conflicts, instrumentals, temporary failures and misses have distinct states. In memory, at most 32 eligible results live for 60 minutes or 10 minutes for misses. ProviderRules honors cache restrictions and serializes requests within the process with at least 1.5 seconds between lyric requests and 1.2 seconds per artwork lane. Backoff honors Retry-After. Cancellations and identity checks guard delayed results.

Lyrics.cs limits UTF-8 size, per-line length, expansion and cue count. Timed content takes priority over untimed annotations. Equal timestamps retain simultaneous text in order. Empty cues allow instrumental rests. Enhanced fragments must reproduce the text, respect graphemes, progress monotonically and end before the next cue. Trailing markers and punctuation never create fabricated word times.

## Rendering and audio

A single CompositionTarget.Rendering subscription gates elapsed-time scene work. A native WPF animation varies the upper contrast scrim over nine seconds when motion is active. It is released on minimize, lock, suspend and exit. No production high-resolution timer request is needed. Energy, palette interpolation, lyric position and artwork poses derive from clocks or held samples, never callback count.

Canvas.hlsl reads a procedural vector field at three spatial frequencies and warps the lookup coordinates of an album-derived colour table. LivingCanvas publishes a 256 × 2 ramp only while its target changes. Lighting.cs maps a 512 × 1 premultiplied texture through Perimeter.hlsl into four non-overlapping edge regions. Regions share one physical-length parameter and matching end texels. Native overlay windows use nonactivating, click-through styles. Display geometry and primary state are rechecked and placement uses physical bounds including negative coordinates.

VerseView keeps three measured neighbours, mounting at most two. Choreography measures phrase options on safe boundaries. ChoreographyTemplates chooses lanes. ChoreographyLayer measures native text and avoids unsafe fitted layouts. ChoreographyMotion derives transforms, word accents, masks and transition state from media time. A scrollable reading surface handles plain or exceptionally large text. The active line is exposed through a single accessibility peer.

Sound owns selected output, loopback and volume. PlaybackAudio validates format, sample width, channel count and alignment. A 5 ms envelope measures multichannel energy and peaks. A 2048-sample window with 1024-sample hop estimates bands below 220 Hz, 220–3000 Hz and above 3000 Hz. Onsets compare fast energy with a slower reference and enforce a refractory interval. The callback publishes bounded snapshots. The short capture buffer has a standard WASAPI fallback. No recording pipeline ships.

## Lifecycle and data

Session and power events advance the generation, stop background activity, close overlays and dismiss ambient mode. Shutdown unsubscribes and disposes sources. Diagnostics keep at most 48 in-memory events with code and exception type. Preferences validates version, structure and ranges before loading, flushes a temporary file and atomically replaces valid settings with backup recovery. The 0.11 schema reads older profiles without changing their files or silently enabling artwork lookup. See PRIVACY.md for paths and network boundaries.
