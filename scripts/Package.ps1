$ErrorActionPreference="Stop"
$dotnet=if(Test-Path .tools/dotnet.exe){".tools/dotnet.exe"}else{"dotnet"}
& $dotnet publish src -c Release -p:Review=false --no-restore -o artifacts/c11/portable
if($LASTEXITCODE){throw "Publish failed"}
$folder="releases/RESONANCE-0.11.1"
if((Get-Item artifacts/c11/portable/RESONANCE.exe).VersionInfo.ProductVersion -notlike "0.11.1*"){throw "Unexpected product version"}
$zip="releases/RESONANCE-0.11.1-win-x64.zip"
New-Item -ItemType Directory -Force "$folder/notices" | Out-Null
Copy-Item artifacts/c11/portable/RESONANCE.exe,LICENSE,QUICK_START.md,THIRD_PARTY_NOTICES.md,PRIVACY.md,CHANGELOG.md,docs/KNOWN_LIMITATIONS.md,SECURITY.md -Destination $folder
Copy-Item docs/NAudio.txt,docs/CsWinRT.txt,docs/Desktop.txt,docs/Dotnet.txt,docs/DotnetNotices.txt -Destination "$folder/notices"
$hash=(Get-FileHash "$folder/RESONANCE.exe").Hash
"$hash  RESONANCE.exe" | Set-Content "$folder/SHA256SUMS.txt" -Encoding ascii
if((Get-ChildItem $folder -Recurse -File).Count -ne 14){throw "Unexpected contents in release"}
Compress-Archive -Path $folder -DestinationPath $zip -Force -CompressionLevel Optimal
"$((Get-FileHash $zip).Hash)  $(Split-Path $zip -Leaf)" | Set-Content "$zip.sha256" -Encoding ascii
$fresh="artifacts/clean-$([Guid]::NewGuid())"
Expand-Archive -Path $zip -DestinationPath $fresh
if((Get-FileHash "$fresh/RESONANCE-0.11.1/RESONANCE.exe").Hash -ne $hash){throw "Archive mismatch"}
"$fresh/RESONANCE-0.11.1/RESONANCE.exe" | Set-Content artifacts/c11/clean.txt
Get-Content "$folder/SHA256SUMS.txt","$zip.sha256"
