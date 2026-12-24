# Polaris release gates

1. Fetch origin/main, confirm provenance and preserve previous release directories.
2. Restore locked dependencies. Inspect runtime notices, project identifiers and the vulnerability feed.
3. Run scripts/Check.ps1 first. Run the Windows regression, native, probe, tour122, isolation, stream, performance and 30-minute endurance checks. Record failures and inspect screenshots. Keep third-party captures private.
4. Publish locally with scripts/Package.ps1. Check the file list, version and hashes. Run scripts/Smoke.ps1 against the fresh extraction.
5. Inspect the staged diff, binary, docs and archive. Exclude personal identifiers, accounts, original audio, downloaded content and user data. Use scripts/Source.ps1 on the reviewed commit.
6. Push only the candidate branch and update the existing review pull request. Record its SHA for review.
7. **Pending owner approval.** Only after review, merge, verify the resulting revision, tag and publish approved assets with SHA-256 checksums.
