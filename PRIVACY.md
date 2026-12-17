# Local data and network activity

Manual launch only. No service, login, advertising, analytics, microphone capture, update check or startup registration. Windows supplies session information and thumbnails. Artwork stays in memory. No Spotify account details are read.

Preferences and up to 100 imported lyric copies of at most 256 KiB each live under %LOCALAPPDATA%\Resonance. Names use track hashes, contents are plain text. Clear them from Lyrics preferences. Exports contain device identifiers, selected source and project URL. Removing this local folder while closed resets data. The .NET single-file host can extract native runtime components beneath the current user's temporary directory.

When using reactive effects, their settings preview or reactive ambient mode, WASAPI analyzes the selected render device including unrelated sounds. Analysis uses a rolling 2,048-sample block and scalar levels. No raw audio is written or transmitted. Windows lock and suspend notifications stop capture.

Only the LRCLIB button initiates an application web request, after you supply a public HTTPS project URL. An HTTPS GET to https://lrclib.net/api/get carries the track, artist, album, duration and a User-Agent naming RESONANCE, version and project URL. The service sees your IP. No redirects, automatic retries or downloaded lyric persistence. Requests serialize with a five-second minimum interval and honor Retry-After. Timeout is seven seconds. Local imports remain available offline. Use only permitted content and follow https://lrclib.net/docs. The music application and Windows have their own network behavior.
