# RESONANCE 0.13.2 · Quick start

**Brave YouTube** · Settings → Lyrics → Follow visible YouTube CC. Enable CC, keep the tab selected and press **3**. See [optional companion setup](CaptionBridge/README.md).

Extract the ZIP to a writable folder and launch RESONANCE.exe manually. Verify the checksum of this unsigned build against a trusted source. Keep Windows security protections enabled.

## Your music

Press **B** or choose RESONANCE Library in the source menu. Add files or folders, then double-click a song or use Enter. Recursive scans skip reparse points. Browse without changing the active source. Starting a library track selects native playback. Pause other players yourself if you want to hear only RESONANCE. Return using External media sessions in the player source menu.

Use the heart for favourites and the three-dot track menu for queue and playlist actions. Create or rename lists in Playlists. UTF-8 M3U imports match indexed files only. M3U8 exports include absolute paths. Keep exports private. Folders lets you rescan a folder or reconnect missing tracks by matching relative paths. Removing a library item preserves the audio file.

The deck controls native volume, progress, shuffle and repeat. Queue → Resume remembers the local position when enabled. Press Play after restarting. The external deck changes Windows output volume instead. Press Player to return to the visual player. In the library, Ctrl+F focuses search. Outside the search field, Ctrl+Space toggles playback and Ctrl+Left or Ctrl+Right changes track.

**Folders → Monitor folders** follows imported roots while the app is open. Allow a moment after each change. Missing tracks stay in your playlists. Reconnect a drive to its old path, or use Relocate after an offline move. Removing a song suppresses automatic reimport at the same path. Use Add files to bring it back.

## Discover

Review Audius terms and privacy in Discover. Enter a search or choose Trending and accept the connection dialog. Enter searches songs. For a name or a release title type your query and choose Artists or Albums, then pick a match. Check the artist handle and version before playing. Look for Load more after a full results page. The track menu offers related tracks, more from the artist and the original page. Disconnect cancels access and removes online queue entries while keeping local ones. Access is checked again at playback. An unavailable recording is never silently replaced. Only local queue entries survive restart. See PRIVACY.md for network details.

## Universal Sync

Press 3 and use Automatic, Lyrics, Captions or Live AI below the text. For a browser, select the playing session in Music sources. Enable automatic lyrics to allow LRCLIB lookups. If a title is ambiguous, choose Lyrics to try a clearly credited music video or import your own text. Adjust This track in Lyrics for an intro (negative delays the text).

Import authorized SRT, WebVTT, SBV or timestamped TXT in Settings → Lyrics. Local sidecars can be named Song.en.srt or Song.hi.vtt beside Song.mp3. Choose Caption language when multiple files exist. TXT accepts a strictly increasing time followed by text on each line, for example [00:05] Welcome. Last open-ended text holds to track end. Use LRC for sung lines and enhanced LRC for verified word timings.

For local files you may process, install Whisper Tiny in Settings → Lyrics. Setup downloads and verifies the CPU runtime and multilingual model (about 82 MB). Optional CUDA 12.4 uses another 457 MB. Enable speech for this session, then select Live AI. Translation is optional. Automatic uses speech only as a fallback after opt-in. Keep native playback volume audible. Recognition runs behind playback.

## Cinema and lyrics

Open **Artwork** in preferences. Compare the complete image with the crop for this window, then adjust horizontal or vertical framing. The recommendation responds to physical window size and DPI. A manual image can be restored to the source cover. Under **Living Canvas**, try Liquid, Atmosphere, Chromatic or Nocturne. Classic keeps the previous effect.

Choose **Lyrics → Animation → Automatic Director** to change composition between phrases. Manual styles remain available. For your own lyric text, start a local track, open **Lyrics → Open Lyric Studio**, then import UTF-8 LRC or type a line per cue. Put the caret on a line and press **F8** as you hear it. The caret advances to the next line. Adjust one cue by 100 ms or all by 250 ms. Use Undo or Redo to correct a pass. The preview follows the file clock. Global and track playback offsets apply in the main player.

**Use on track** stores a private working copy. **Export LRC** saves a separate file by default. A track change detaches recording and saving to the track. Export your text before closing. Only timed cues play in a partially stamped document. Untimed lines remain editable.

Press **1** for album, **2** for Cinema, **3** for lyrics, **4** for ambient. **F11** toggles fullscreen. **Esc** exits it. Space plays or pauses. Arrow keys change tracks. Press comma for preferences. **E** expands the player.

Press **M** to switch reduced motion on or off in RESONANCE only. Set Living Canvas speed above zero for moving gradients. Untimed text uses the scrolling reader. Cinema now frames covers automatically and only crops when permitted, sufficiently detailed and close to the display aspect ratio. Choose an authorized local image in Artwork. Fallback files may be named cover.jpg, folder.jpg, cover.png or folder.png.

For local lyrics, put a UTF-8 .lrc alongside the audio with the same base filename, or import an LRC, enhanced LRC or text file. Manual imports have priority. Adjust per-track timing in Lyrics. Automatic LRCLIB and high-resolution artwork requests are separate opt-ins. Online streams use a restricted presentation.

**G** toggles player lighting. Desktop and ambient switches are separate. Audio analysis → Local playback defaults to RESONANCE only on Windows build 20348 or newer. If unavailable, manually select Windows mix to include other sounds. External sessions use the selected output mix. **A** enters ambient by default. Idle activation starts off. A key or deliberate pointer movement dismisses ambient. Use Windows lock for security.

Use `--portable` to store data beside the executable. Keep UserData private. Back up older profiles first. Earlier releases should use separate profiles after migration.
For YouTube, turn on Follow visible YouTube CC in Settings → Lyrics. Keep CC enabled in the selected Brave tab and leave Brave unminimized. Enable Show lyrics and captions in Ambient once if desired. Use 3 then F11 for fullscreen Lyrics or 4 for Ambient. The optional HTML5 extension is unnecessary for YouTube.
