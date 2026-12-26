$ErrorActionPreference='Stop'
Push-Location (Split-Path $PSScriptRoot)
try {
    $files = git ls-files
    if ($LASTEXITCODE) { throw 'Git index unavailable' }
    foreach ($file in $files) {
        if ($file -notmatch '^(?:[\w.-]+\.md|\.gitignore|\.gitattributes|SHA256SUMS\.txt|PowerOfMusic-[\d.]+\.zip|\.github/workflows/[\w-]+\.yml|\.agents/skills/pom-[\w-]+/(SKILL.md|agents/openai.yaml)|Mod/([\w-]+\.cs|manifest.xml|PowerOfMusic.csproj|Localization/(en|zh).csv)|Tests/[\w.-]+\.(cs|csproj|ps1|py)|(?:Research|Tasks|docs|Templates)/.+\.md)$') {
            throw "Unexpected tracked path $file"
        }
        if ($file -notmatch '\.zip$' -and (Get-Content -LiteralPath $file -Raw) -match '(?i)[a-z]:[\\/]Users[\\/]|github_pat_[a-z0-9_]{20,}|gh[pousr]_[a-z0-9]{30,}|-----BEGIN [A-Z0-9 ]*PRIVATE KEY-----') { throw "Review $file for private data" }
    }
    $manifest=([xml](Get-Content Mod/manifest.xml -Raw)).Manifest
    $project=([xml](Get-Content Mod/PowerOfMusic.csproj -Raw)).Project
    if ($manifest.ID -cne 'power_of_music' -or $manifest.Name -cne '磁带复兴' -or $manifest.ModVersion -ne $project.PropertyGroup.Version) { throw 'Source version or identity mismatch' }
    foreach ($lang in 'zh','en') {
        $keys=Get-Content "Mod/Localization/$lang.csv" | ForEach-Object {($_ -split ',',2)[0]}
        if (($keys|Sort-Object -Unique).Count -ne $keys.Count -or ($keys -match '^power_of_music_cassette(1[0-4]|[1-9])[ld]?$').Count -ne 42) { throw "Invalid $lang tape keys" }
        if ($lang -eq 'zh') {$zh=$keys} elseif (Compare-Object $zh $keys -CaseSensitive) {throw 'Localization keys differ'}
    }
    $guide=Get-Content AGENTS.md -Raw
    foreach ($skill in Get-ChildItem .agents/skills -Directory) {
        $name=$skill.Name
        if (!$guide.Contains($name) -or !(Test-Path "$skill/agents/openai.yaml") -or (Get-Content "$skill/SKILL.md" -Raw) -notmatch "(?m)^name: $name\s*$") { throw "Skill registration $name" }
    }
    foreach ($file in $files -match '\.md$') {
        foreach ($link in [regex]::Matches((Get-Content -LiteralPath $file -Raw),'\]\((?!https?://|#)([^)#]+)')) {
            $target=[IO.Path]::Combine([IO.Path]::GetDirectoryName($file),$link.Groups[1].Value)
            if (!(Test-Path -LiteralPath $target)) { throw "Broken link in $file -> $target" }
        }
    }
    $packages=foreach ($line in Get-Content SHA256SUMS.txt) {
        if ($line -notmatch '^([a-f0-9]{64})  (PowerOfMusic-(\d+\.\d+\.\d+)\.zip)$') {throw 'Invalid checksum record'}
        $hash,$path,$version=$Matches[1],$Matches[2],$Matches[3]
        if ((Get-FileHash $path).Hash -ne $hash) {throw "Checksum mismatch $path"}
        $archive=[IO.Compression.ZipFile]::OpenRead((Resolve-Path $path).Path)
        try {
            $expected='manifest.xml','PowerOfMusic.dll','Localization/en.csv','Localization/zh.csv' | ForEach-Object {"power_of_music/$_"}
            if (Compare-Object $expected $archive.Entries.FullName -CaseSensitive) {throw "Unexpected contents $path"}
            $reader=[IO.StreamReader]::new($archive.GetEntry('power_of_music/manifest.xml').Open())
            try { $info=([xml]$reader.ReadToEnd()).Manifest } finally { $reader.Dispose() }
            if ($info.ModVersion -ne $version -or $info.ID -cne 'power_of_music') {throw "Archive identity mismatch $path"}
        } finally {$archive.Dispose()}
        $path
    }
    if (!$packages -or (Compare-Object @($packages) @($files -match '\.zip$') -CaseSensitive)) {throw 'Package list mismatch'}
    "Public checks passed for $packages"
} finally {Pop-Location}
