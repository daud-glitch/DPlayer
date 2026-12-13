param(
  [Parameter(Mandatory=$true)][string]$ReleaseDir,
  [Parameter(Mandatory=$true)][string]$OutputDir,
  [Parameter(Mandatory=$true)][string]$Version,
  [Parameter(Mandatory=$true)][string]$PublisherThumbprint
)
$ErrorActionPreference = 'Stop'
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw 'Invalid release version' }
if ($PublisherThumbprint -notmatch '^[A-Fa-f0-9]{40}$') { throw 'Invalid certificate thumbprint' }
$setup = Join-Path $ReleaseDir "DPlayer-Setup-$Version-x64.exe"
$portable = Join-Path $ReleaseDir "DPlayer-Portable-$Version-x64.zip"
$sources = Join-Path $ReleaseDir "corresponding-source.zip"
$manifest = Join-Path $ReleaseDir "manifest.json"
$signature = Join-Path $ReleaseDir "manifest.sig"
foreach ($path in @($setup,$portable,$sources,$manifest,$signature)) {
  if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing reviewed release file: $path" }
}
$sig = Get-AuthenticodeSignature -FilePath $setup
if ($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Thumbprint -ne $PublisherThumbprint) { throw 'Installer signature not verified against trusted publisher' }
if ((Test-Path $OutputDir) -and (Get-ChildItem $OutputDir -Force)) { throw 'Use an empty staging directory' }
$dest = Join-Path $OutputDir "dplayer/files/v$Version"
New-Item -ItemType Directory -Force $dest | Out-Null
foreach ($path in @($setup,$portable,$sources,$manifest,$signature)) { Copy-Item -LiteralPath $path -Destination $dest }
Get-ChildItem $dest -File | Sort-Object Name | ForEach-Object { "$( (Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant() )  $($_.Name)" } | Set-Content (Join-Path $dest 'SHA256SUMS.txt') -Encoding ascii
# Do not activate a release feed. Review the externally signed manifest, portable executable and exact sources, then deploy assets before feed.
Write-Host "Staged assets only at $dest. Production feed not changed."
