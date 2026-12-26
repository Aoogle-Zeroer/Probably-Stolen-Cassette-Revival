param(
    [Parameter(Mandatory)][string]$Package,
    [Parameter(Mandatory)][ValidatePattern('^[a-fA-F0-9]{64}$')][string]$ExpectedHash
)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$source=([xml](Get-Content "$root/Mod/manifest.xml" -Raw)).Manifest
$version=$source.ModVersion
if ($version -notmatch '^\d+\.\d+\.\d+$') {throw 'Invalid source version'}
$name="PowerOfMusic-$version.zip"
$dest=Join-Path $root $name
$record=Join-Path $root SHA256SUMS.txt
if ((Get-FileHash -LiteralPath $Package).Hash -ne $ExpectedHash) {throw 'Acceptance hash mismatch'}
if ((Test-Path $dest) -or (Select-String -SimpleMatch $name -Path $record)) {throw 'Version already published'}
$archive=[IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $Package).Path)
try {
    $expected='manifest.xml','PowerOfMusic.dll','Localization/en.csv','Localization/zh.csv' | ForEach-Object {"power_of_music/$_"}
    if (Compare-Object $expected $archive.Entries.FullName -CaseSensitive) {throw 'Unexpected package contents'}
    $reader=[IO.StreamReader]::new($archive.GetEntry('power_of_music/manifest.xml').Open())
    try { $info=([xml]$reader.ReadToEnd()).Manifest } finally {$reader.Dispose()}
    if ($info.ModVersion -ne $version -or $info.ID -cne 'power_of_music' -or $info.Name -cne $source.Name) {throw 'Wrong package identity'}
} finally { $archive.Dispose() }
[IO.File]::Copy((Resolve-Path -LiteralPath $Package).Path,$dest,$false)
try {
    if ((Get-FileHash $dest).Hash -ne $ExpectedHash) {throw 'Copy mismatch'}
    Add-Content $record "$($ExpectedHash.ToLowerInvariant())  $name" -Encoding ascii
} catch {Remove-Item -LiteralPath $dest;throw}
"Added $name locally. Review and stage the package and SHA256SUMS.txt."
