# CaptionSync 0.13.1

Both browser options default off. Windows Accessibility matches browser windows by title and checks the YouTube watch URL locally. Only visible caption runs are mirrored. Optional extension shares selected media title, timing, language and current CC locally through a current-user native host and pipe. Registration changes per-user browser host keys. No caption archive, image capture or external caption upload. LRCLIB consent remains separate.

# Universal Sync 0.13.0

With automatic lyrics enabled, recognized browser music can send normalized artist, song, album and duration to LRCLIB. Explicit Lyrics mode relaxes the music signal requirement. Imported subtitles remain in the profile Captions directory, indexed by local path or metadata hash and duration. Delete that directory with the app closed to clear copies.

Optional setup contacts GitHub and Hugging Face and their download hosts. No audio is involved. The verified archives and model remain under Speech-1.8.2 in the profile. Remove this folder while closed to uninstall. Speech consent is session-only. Local recognition feeds RESONANCE process-loopback PCM over a private pipe to whisper-cli. No raw audio or transcript files are saved. Visual analysis has separate output-mix settings.

# Privacy · Polaris 0.12.2

RESONANCE runs on demand. It has no telemetry, advertising, account, update check or background service. A fresh profile makes no application requests for artwork or lyrics until you opt in. Existing LRCLIB preferences migrate from previous versions. Artwork has independent consent.

## Local processing

Folder monitoring is opt-in. It follows changes only while RESONANCE runs. The shelf includes the monitoring preference and paths excluded from automatic import. The application never deletes your source music. Lyric Studio uses your local track and the native playback clock. Use on track writes a private LRC under LyricImports and retains a backup of the previous managed copy when replaced. Export writes to the location you choose. Imported text, edits and timing information stay local. No lyric provider receives your Studio text.

Library mode stores file paths and tags in library.json and selected image paths in Covers under the profile. Close the app and remove these entries to forget them. Do not distribute UserData. shelf.json stores folders, playlists, favourites, recent IDs, offsets, local queue and playback options. bookmark.json can store an optional local playback position. Backups and damaged copies can contain old entries. Exported M3U8 files contain local paths. Keep them private. Music stays in place. Local lookup requires a title distinct from the filename stem and a nonempty artist. Older entries without that check need a rescan for online lookup.

Windows media sessions supply application IDs, playback capabilities, timing, title, artist, album and available artwork. If a preferred app is unavailable, automatic selection can include browser tabs or another active source. Online settings apply to any selected session, so turn them off before playing private material. RESONANCE sends supported commands to the selected session. It never needs music credentials.

Local playback defaults to **RESONANCE only**, using Windows process loopback including child processes. If isolation is unavailable it remains off until you select Windows mix. External sessions and the optional mix analyze **all sound on the selected output** via WASAPI. Audius playback disables the analyzer. The microphone is unused. Samples and FFT buffers stay in process memory. No audio is recorded, written to disk or transmitted. The external speaker affects Windows volume. Native volume is separate. Idle activation uses Windows' last-input time. Lock and suspend handlers stop audio analysis and overlays. Ambient Cinema provides no authentication or lock protection.

## Audius

Discover requires a connection confirmation before search or trending. It sends searches, app name, selected artist, album and track IDs to api.audius.co. Artwork requests use HTTPS Audius nodes on selected domains listed in src/Audius.cs. The Windows player follows the provider's streaming endpoint. Service nodes can see IP, request headers and playback traffic. RESONANCE does not download songs for offline use or maintain a persistent Audius catalogue. Playback buffers are handled by Windows. Online queue items stay in memory for the app session. Closing the browser window does not cancel queued playback. Discover → Disconnect cancels requests, stops an active stream and removes online queue entries. Switching to external sessions stops playback. Exiting clears the session. No bearer tokens or account sign-in. Audius metadata is not forwarded to MusicBrainz or LRCLIB.

Review the [Audius API terms](https://audius.co/documents/ApiTerms.pdf) and [privacy policy](https://audius.co/documents/PrivacyPolicy.pdf). Opening an artist's track or policy link launches your default browser and its own privacy settings apply.

## Independent online options

| Switch | Request and recipients | Storage |
| --- | --- | --- |
| Lyrics → Automatic lyrics | HTTPS to lrclib.net/api/get or /api/search with title, artist and, for the exact request, album and rounded duration. Local matches come first. | Limited reuse in memory when permitted. Save a match or enable automatic saving only with permission. |
| Artwork → Look up larger covers | HTTPS recording search to musicbrainz.org with title, artist, album and duration window. A selected release ID goes to coverartarchive.org and may be redirected to archive.org or its subdomains. No thumbnail is uploaded. | At most four eligible verified covers within an 80 MiB decoded pixel budget for up to 30 minutes in memory. Current art remains on screen while in use. No downloaded artwork files. |

Requests use an application version and authorized developer identifier on the LRCLIB and MusicBrainz clients. Only the application name and version go to image hosts. Hosts also receive routine network metadata such as IP address. Official public builds use the project URL https://github.com/CrimsonAbhishek/RESONANCE for identification. No API secrets or cookies are used. Results can be incomplete. Timeouts, throttles and provider restrictions retain local playback. The app disallows reuse for no-store, no-cache and other restrictive cache responses. Permission to obtain a response does not itself grant media rights.

## Manage your data

Standard storage is %LOCALAPPDATA%\Resonance. With --portable it is UserData beside the executable. Settings and backup use preferences-11.json and .bak. Older preferences remain untouched. Presets include source, audio device and monitor identifiers. Keep these files private. Session diagnostics are bounded in memory and show event codes and exception types without titles, audio, file paths or the client contact.

LyricImports holds your own imports. LyricCache holds up to 100 managed provider copies. File names derive from a hash of the track identity and, where available, its duration. Text is stored locally in readable form. Lyrics → Clear provider copies stops automatic saving and removes managed copies. Older files under Lyrics remain available to earlier versions. Clearing in Polaris masks prior provider copies in this profile and retains imports. Artwork → Clear artwork memory resets cached covers. Turn off lookup to prevent another request. To remove all local content, exit the app, back up wanted imports and remove only the relevant profile directory and any presets you exported. Standard .NET native bundle extraction may leave runtime files in the user's temporary directory.

Review [LRCLIB documentation](https://lrclib.net/docs), [MusicBrainz API usage](https://musicbrainz.org/doc/MusicBrainz_API/Rate_Limiting) and [Cover Art Archive API](https://musicbrainz.org/doc/Cover_Art_Archive/API) before redistribution.
