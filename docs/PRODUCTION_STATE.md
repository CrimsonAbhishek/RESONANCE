# Handoff · 2026-12-17

M0 through M6 have runnable implementations. M7 review and M8 packaging produced 0.9.0 for owner assessment. Public release gates remain open. The Windows executable is releases/RESONANCE/RESONANCE.exe. The ZIP has a separate SHA-256 file. No remote or publication.

Start with README and TEST_REPORT. Local SDK is .tools/dotnet.exe. Builds and captures under artifacts are deliberately ignored. Use scripts/Review.ps1 for a live desktop regression. Review forces motion on in an isolated profile. Windows client animations were off here. Reduced motion defaults to that Windows preference for new profiles, and is independently adjustable. Early smoke testing created local preferences before this default changed. Check the actual switch when comparing visuals.

The sandbox created .git as CodexSandboxOffline. The owner account may need a per-invocation git -c safe.directory=D:/AURA status in this known local checkout. No global Git trust setting changed. The separate source archive is usable in a new checkout.

Next work in priority order:
1. Gather owner criticism on compact, wide and ambient views. Check focus and typography at real 125%, 150% and 200% scaling.
2. Exercise lock, resume, USB output removal, display changes and disconnect with mixed DPI and verify overlay placement. Repeat profiling with 4K and lower-end hardware.
3. Confirm Spotify account-specific capabilities with user-directed testing, and use a real developer project URL for authorized network tests. No project URL has been published.
4. Extend soak to hours. Profile frame spikes and transparent window redraw. Arrange accessibility, signing and public security contact review before promotion.
