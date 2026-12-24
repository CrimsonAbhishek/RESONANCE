$ErrorActionPreference='Stop'
$version=([xml](Get-Content -Raw src/RESONANCE.csproj)).Project.PropertyGroup.Version | Where-Object {$_} | Select-Object -First 1
if($version -notmatch '^\d+\.\d+\.\d+$'){throw 'Invalid version'}
$dotnet=if(Test-Path .tools/dotnet.exe){".tools/dotnet.exe"}else{"dotnet"}
& $dotnet publish src -c Release -p:Review=false --no-restore -o artifacts/$version/portable
if($LASTEXITCODE){throw "Publish failed"}
$folder="releases/RESONANCE-$version"
if((Get-Item artifacts/$version/portable/RESONANCE.exe).VersionInfo.ProductVersion -notlike "$version*"){throw "Unexpected product version"}
$zip="releases/RESONANCE-$version-win-x64.zip"
New-Item -ItemType Directory -Force "$folder/notices" | Out-Null
Copy-Item artifacts/$version/portable/RESONANCE.exe,LICENSE,QUICK_START.md,THIRD_PARTY_NOTICES.md,PRIVACY.md,CHANGELOG.md,docs/KNOWN_LIMITATIONS.md,docs/TEST_REPORT.md,SECURITY.md -Destination $folder
Copy-Item docs/NAudio.txt,docs/CsWinRT.txt,docs/Desktop.txt,docs/Dotnet.txt,docs/DotnetNotices.txt -Destination "$folder/notices"
((Get-Content README.md | Select-Object -First 9) -join [Environment]::NewLine).Replace('docs/TEST_REPORT.md','TEST_REPORT.md').Replace('docs/KNOWN_LIMITATIONS.md','KNOWN_LIMITATIONS.md') | Set-Content "$folder/README.md" -Encoding utf8
$hash=(Get-FileHash "$folder/RESONANCE.exe").Hash
"$hash  RESONANCE.exe" | Set-Content "$folder/SHA256SUMS.txt" -Encoding ascii
New-Item -ItemType Directory -Force "$folder/CaptionBridge" | Out-Null
Copy-Item CaptionBridge/manifest.json,CaptionBridge/worker.js,CaptionBridge/observe.js,CaptionBridge/README.md -Destination "$folder/CaptionBridge"
if((Get-ChildItem $folder -Recurse -File).Count -ne 20){throw "Unexpected contents in release"}
Compress-Archive -Path $folder -DestinationPath $zip -Force -CompressionLevel Optimal
"$((Get-FileHash $zip).Hash)  $(Split-Path $zip -Leaf)" | Set-Content "$zip.sha256" -Encoding ascii
$fresh="artifacts/clean-$([Guid]::NewGuid())"
Expand-Archive -Path $zip -DestinationPath $fresh
if((Get-FileHash "$fresh/RESONANCE-$version/RESONANCE.exe").Hash -ne $hash){throw "Archive mismatch"}
"$fresh/RESONANCE-$version/RESONANCE.exe" | Set-Content artifacts/$version/clean.txt
Get-Content "$folder/SHA256SUMS.txt","$zip.sha256"
