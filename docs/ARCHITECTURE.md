# Architecture

Player.xaml defines shared controls. Player.cs builds the view and routes user commands. Lifecycle.cs owns the WPF compositor callback, 600 ms session refresh, display reconciliation, idle decisions and session boundary hooks. Media.cs binds Windows GSMTC sessions, subscribes to property changes, bounds thumbnails, runs decoding off the UI thread and estimates position between timeline snapshots.

Sound.cs feeds mono samples from NAudio WASAPI callbacks to a fixed 2048-point Hann FFT. Bins split at 220 Hz and 3 kHz. A moving energy threshold and refractory interval drive pulse. Lighting.cs clusters 40-pixel thumbnails, interpolates two tones and masks four gradient strips in the player or nonactivating layered windows. Native display interface names key settings where available.

Lyrics.cs handles timestamps, bounded local copies and an optional HTTPS client. VerseView.cs chooses lines by current playback position and applies motion relative to media time. Preferences.cs validates JSON and replaces files through a same-directory temporary file. Settings.cs edits the shared preferences. Test-only compilation adds tests/Review.cs. No background daemon or local server.
