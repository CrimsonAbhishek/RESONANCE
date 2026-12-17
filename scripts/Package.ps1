$ErrorActionPreference="Stop"
$dotnet=if(Test-Path .tools/dotnet.exe){".tools/dotnet.exe"}else{"dotnet"}
& $dotnet publish src -c Release -p:Review=false --no-restore -o artifacts/player
if($LASTEXITCODE){throw "Publish failed"}
$folder="releases/RESONANCE"
$zip="releases/RESONANCE-0.9.0-win-x64.zip"
New-Item -ItemType Directory -Force "$folder/notices" | Out-Null
Copy-Item artifacts/player/RESONANCE.exe,LICENSE,QUICK_START.md,THIRD_PARTY_NOTICES.md,PRIVACY.md,CHANGELOG.md,docs/KNOWN_LIMITATIONS.md,SECURITY.md -Destination $folder
Copy-Item docs/NAudio.txt,docs/CsWinRT.txt,docs/Desktop.txt,docs/Dotnet.txt,docs/DotnetNotices.txt -Destination "$folder/notices"
$hash=(Get-FileHash "$folder/RESONANCE.exe").Hash
"$hash  RESONANCE.exe" | Set-Content "$folder/SHA256SUMS.txt" -Encoding ascii
if((Get-ChildItem $folder -Recurse -File).Count -ne 14){throw "Unexpected contents in release"}
Compress-Archive -Path $folder -DestinationPath $zip -Force -CompressionLevel Optimal
"$((Get-FileHash $zip).Hash)  $(Split-Path $zip -Leaf)" | Set-Content "$zip.sha256" -Encoding ascii
$fresh="artifacts/clean-$([Guid]::NewGuid())"
Expand-Archive -Path $zip -DestinationPath $fresh
if((Get-FileHash "$fresh/RESONANCE/RESONANCE.exe").Hash -ne $hash){throw "Archive mismatch"}
"$fresh/RESONANCE/RESONANCE.exe" | Set-Content artifacts/clean.txt
Get-Content "$folder/SHA256SUMS.txt","$zip.sha256"
