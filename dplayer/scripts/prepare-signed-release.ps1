param(
  [Parameter(Mandatory=$true)][string]$PublisherThumbprint,
  [Parameter(Mandatory=$true)][string]$ReleaseKeyFingerprint,
  [Parameter(Mandatory=$true)][string]$ReviewedCorrespondingSource,
  [Parameter(Mandatory=$true)][string]$OutputDir,
  [Parameter(Mandatory=$true)][string]$SignTool,
  [Parameter(Mandatory=$true)][string]$ISCC
)
$ErrorActionPreference='Stop'
$version='0.1.0'
if ($PublisherThumbprint -notmatch '^[A-Fa-f0-9]{40}$' -or $ReleaseKeyFingerprint -notmatch '^[A-Fa-f0-9]{40}$') { throw 'Explicit trusted certificate and release key fingerprints required' }
if (-not (Test-Path -LiteralPath $ReviewedCorrespondingSource -PathType Leaf)) { throw 'Reviewed corresponding-source archive required' }
$publish=Join-Path $PWD 'dplayer/out/publish'
if (-not (Test-Path (Join-Path $publish 'runtime-source-inventory.tsv'))) { throw 'Rebuild preview with source inventory first' }
if ((Test-Path $OutputDir) -and (Get-ChildItem $OutputDir -Force)) { throw 'Use an empty output directory' }
New-Item -ItemType Directory -Force $OutputDir | Out-Null
function Sign-Verified([string]$File) {
  & $SignTool sign /fd sha256 /tr https://timestamp.digicert.com /td sha256 /s My /sha1 $PublisherThumbprint $File
  if ($LASTEXITCODE -ne 0) { throw "SignTool failed: $File" }
  & $SignTool verify /pa /all /tw $File
  if ($LASTEXITCODE -ne 0) { throw "Signature verification failed: $File" }
  $s=Get-AuthenticodeSignature -FilePath $File
  if ($s.Status -ne 'Valid' -or $s.SignerCertificate.Thumbprint -ne $PublisherThumbprint -or -not $s.TimeStamperCertificate) { throw "Wrong publisher or missing trusted timestamp: $File" }
}
Sign-Verified (Join-Path $publish 'DPlayer.exe')
& $ISCC dplayer/installer/DPlayer.iss
if ($LASTEXITCODE -ne 0) { throw 'Installer build failed' }
$setup=Join-Path $PWD "dplayer/out/installer/DPlayer-Setup-$version-x64.exe"
Sign-Verified $setup
Copy-Item $setup $OutputDir
Compress-Archive -Path "$publish/*" -DestinationPath (Join-Path $OutputDir "DPlayer-Portable-$version-x64.zip")
Copy-Item -LiteralPath $ReviewedCorrespondingSource -Destination (Join-Path $OutputDir 'corresponding-source.zip')
$assets=@(Get-ChildItem $OutputDir -File | Sort-Object Name | ForEach-Object {
  @{name=$_.Name;size=$_.Length;sha256=(Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()}
})
$manifest=Join-Path $OutputDir 'manifest.json'
@{version=$version;platform='windows-x64';publisher='Muhammad Daud';assets=$assets} | ConvertTo-Json -Depth 5 | Set-Content $manifest -Encoding utf8
& gpg --batch --local-user $ReleaseKeyFingerprint --output (Join-Path $OutputDir 'manifest.sig') --detach-sign $manifest
if ($LASTEXITCODE -ne 0) { throw 'Manifest signing failed' }
Write-Host 'Signed candidate staged; verify installer and portable playback before activating production feed.'
