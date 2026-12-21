# Security reporting

This is an unsigned, local Windows release candidate. Confirm the distribution channel and compare SHA-256 with a trusted copy before launching. Do not lower Windows security settings. A checksum alone does not authenticate the publisher.

Report vulnerabilities privately to the project owner via the channel used to receive the build. There is no public reporting endpoint yet. Include build version, Windows build, impact and the smallest safe reproduction with synthetic metadata. Omit personal profiles, screenshots of unrelated windows, credentials, downloaded media and private contacts. Do not publish exploitable details before coordination.

The product uses normal user permissions, bounded input, TLS, restricted archive redirects, fixed provider hosts, locked packages and local settings validation. Third-party media, lyric files and presets should be treated as untrusted content. Report parsing or decoding failures even if the app recovers. Diagnostic summaries are available in About. Release maintainers should audit transitive components and update the self-contained runtime when fixes become available.
