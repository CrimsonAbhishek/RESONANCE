# Engineering decisions · Polaris 0.12.2

- Director uses a local tempo tag when available. Cue times, repeated phrases, punctuation and gaps supply the remaining inputs. Decisions are design heuristics. Live energy is reserved for the canvas and lighting so pausing and seeking do not alter the cut list.
- Use the current physical viewport for crop decisions. Retain the WPF image, crop it at decoded resolution and defer scaling until presentation. Source dimensions and decoded dimensions have distinct labels.
- Keep monitoring off until selected. Coalesce events, reconcile on setup, overflow, reconnect and periodic refresh, and retain the identity of offline entries. Avoid matching an unrelated song by name after an offline move.

- Keep WPF, NAudio and the native MediaPlayer backend. Use the [Windows process-loopback interface](https://learn.microsoft.com/en-us/samples/microsoft/windows-classic-samples/applicationloopbackaudio-sample/) to isolate local audio on supported builds. Keep explicit Windows mix support. Session app IDs do not uniquely identify playback processes.
- Preserve [Audius](https://docs.audius.co/api/) as the opt-in catalogue. Only public tracks with confirmed access can start. The provider controls territory, opt-outs and access. Successful playback on the test connection establishes no blanket availability in India. No account or confidential provider key is shipped. Keep synchronized visualizations and lyric lookup off for these streams.
- [Jamendo authentication](https://developer.jamendo.com/v3.0/authentication) requires a registered private client ID. Its [API terms](https://devportal.jamendo.com/api_terms_of_use) restrict credential sharing and define noncommercial use. [SoundCloud API terms](https://developers.soundcloud.com/docs/api/terms-of-use) restrict competing on-demand aggregation without explicit licensing. Neither path demonstrated permission to ship this keyless player and provide full-track availability in India. No integrations or sample credentials were added.
- Retain conservative MusicBrainz release matching. Use one short Retry-After retry, otherwise keep the local sleeve. The [Apple Search API overview](https://developer.apple.com/library/archive/documentation/AudioVideo/Conceptual/iTuneSearchAPI/) describes promotional use conditions. No blanket permission was established for use as a replacement fullscreen visualizer cover.
- Keep one render subscription. A 144 Hz callback cadence does not divide evenly into 60 Hz. The balanced gate now accepts more active callbacks to avoid waiting for a third refresh. Use the lower performance preset while gaming. Report accepted elapsed intervals separately from actual presentation.

# Engineering decisions · Symphony

## Preserve the product

Checkpoint checkpoint-0.10.0-before-symphony at 6d93b6f precedes this work. The earlier portable executables and ZIPs remain separate. Read previous settings, write only the new profile version and keep user lyric imports out of managed eviction. Use a temporary profile and a separate Windows test publisher for package verification.

## Keep WPF for measured reasons

The application needs native text shaping, accessible controls, per-monitor windows and low-cost shader motion. WPF and existing Direct3D pixel shader integration meet these constraints without an embedded browser, new runtime, Direct3D surface sharing or a process boundary. The compact and expanded modes use different hierarchies. A deterministic scene planner replaces a fixed stack of lyric lines. Native shaping takes priority over a decorative layout when text exceeds a lane. The visual direction was informed by local design, shader-programming and visual-iteration guidance, with separate source reviews of playback, providers and typography. No third-party visual assets were generated for the player.

Repeated tests on the same display compared the original dual callback plus 7 ms timer, a compositor subscription alone, a scoped precision request, a timer driving scene work and a retained WPF property animation. A native animation sustained the best callback pacing in both comparisons. The upper scrim now changes opacity from 1 to 0.925 in nine seconds with a smooth reversal. This animates the local contrast field without changing text or cover opacity. One subscription drives time-based scene updates. Balanced caps at 72 so two refresh periods can align on the measured approximately 144 Hz desktop. Desktop edges retain a separate 60 update limit. Power-saving, reduced-motion, hidden and suspended states release the native animation. The timer test is excluded from release. The improvement costs more active composition time, especially on the desktop overlay. The measured results and scope are in TEST_REPORT.

The custom perimeter shader remains because one shared arc, a small premultiplied texture and four clipped tiles avoid shading the whole transparent desktop. The Living Canvas shader uses a locally generated vector field, warped sampling and a small perceptual colour table. This leaves cycle-heavy palette estimation and soft backdrop generation outside the frame loop. Retain the existing logo and original paths. Reference system fonts instead of redistributing them.

## Providers and licensing

The optional [LRCLIB API](https://lrclib.net/docs.txt) is identified with application name, assembly version and maintainer contact. Registration and a shared API secret are unnecessary. The conservative process-wide spacing and limited recovery attempts leave headroom. User permission is required independently of HTTP cache eligibility.

[MusicBrainz guidance](https://musicbrainz.org/doc/MusicBrainz_API/Rate_Limiting) drives a separately consented client with identification, pacing and server backoff. [Cover Art Archive](https://musicbrainz.org/doc/Cover_Art_Archive/API) supplies a candidate front image only after corroboration. No local artwork archive is built. Keep the session thumbnail when uncertain. [Apple's search API](https://developer.apple.com/library/archive/documentation/AudioVideo/Conceptual/iTuneSearchAPI/) was considered and excluded because this product is an independent companion without a store promotion flow. This release contains no paid API, client modification or protected-service extraction.

The supplied executable uses the approved client contact. Source and review archives exclude local build properties. Switch to a real project repository URL where accepted before public release. The application itself remains MIT and the owner review remains private.

## Testing boundary

No system security or display configuration changes. Protected locks, sleep, actual device removal and forced source playback are excluded from unattended tests. Review builds use controlled Windows publication, synthetic inputs, earlier session artwork and opt-in live provider requests. The real executable is tested in a separate directory. DWM desktop timing and accepted callback intervals are reported separately. System-wide traces were avoided to limit unrelated process data. No app-specific presentation rate is asserted.
