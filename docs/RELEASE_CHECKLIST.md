# Release checklist · 0.11.0

## Local owner candidate

- [x] Checkpoint and baseline tests, visuals and timing. Recheck prior executable hashes.
- [x] Compile both shader programs from the included HLSL. Build the WPF application and test-only executable separately.
- [x] Run deterministic regression, private Windows transport, WASAPI, live LRCLIB, provider fallback, visual, timing and short churn tests using isolated profiles.
- [x] Inspect real render targets, consecutive frames and actual portable application windows. Retest visual corrections.
- [x] Restore locked dependencies, run the transitive NuGet vulnerability check and inspect licence inventory and asset provenance.
- [x] Publish a self-contained win-x64 executable, notices, user guide, limitations and SHA-256. Extract the ZIP, compare the executable hash, launch with --portable and verify shutdown.
- [x] Separate creative captures from the MIT source. Keep the provider configuration out of source, test output and review evidence.
- [x] Capture the private review package and compare against 0.10.0. Use the included evidence files for raw measurements and coverage.

## Before a wider release

- [ ] Retest larger covers on the live services and check identification policies. Replace private developer contacts with an accepted public project URL once authorized.
- [ ] Qualify the full-screen suppression branch with foreground ownership, evaluate independent presentation timing and lower desktop overlay latency.
- [ ] Test a clean Windows machine, a second physical display, mixed scales, HDR, sleep, lock, long playback and assistive technology.
- [ ] Establish public support and vulnerability reporting channels. Refresh dependency checks. Publish only with separate owner authorization.
