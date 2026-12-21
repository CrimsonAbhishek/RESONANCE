$ErrorActionPreference='Stop'
$version=([xml](Get-Content -Raw src/RESONANCE.csproj)).Project.PropertyGroup.Version | Where-Object {$_} | Select-Object -First 1
if($version -notmatch '^\d+\.\d+\.\d+$'){throw 'Invalid version'}
$repo=(Get-Location).Path.Replace('\','/')
$zip="releases/RESONANCE-$version-source.zip"
git -c safe.directory=$repo archive --format=zip --output=$zip HEAD
if($LASTEXITCODE){throw 'Source export failed'}
"$((Get-FileHash $zip).Hash)  $(Split-Path $zip -Leaf)" | Set-Content "$zip.sha256" -Encoding ascii
Get-Content "$zip.sha256"
