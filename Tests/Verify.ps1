param([string]$GameDir=$env:PROBABLY_STOLEN_DIR)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
if (!$GameDir) {
    $GameDir = Get-PSDrive -PSProvider FileSystem | ForEach-Object {
        foreach ($relative in 'Steam/Steam/steamapps','SteamLibrary/steamapps','Steam/steamapps','Program Files (x86)/Steam/steamapps') {
            $path=Join-Path $_.Root "$relative/common/Probably Stolen"
            if (Test-Path "$path/Probably Stolen_Data/Managed/Assembly-CSharp.dll") { $path }
        }
    } | Select-Object -Unique
    if (@($GameDir).Count -ne 1 -or !$GameDir) { throw 'Specify one game installation with -GameDir' }
}
$lib=Join-Path $GameDir 'Probably Stolen_Data/Managed'
foreach($config in 'Debug','Release'){
    dotnet build "$root/Mod" -c $config "-p:GameDir=$GameDir" --nologo
    if($LASTEXITCODE){throw 'Build failed'}
}
dotnet run --project $PSScriptRoot -c Release "-p:GameDir=$GameDir"
if($LASTEXITCODE){throw 'Regression failed'}
$folder="$root/artifacts/dev/power_of_music"
$dll="$folder/PowerOfMusic.dll"
[void](New-Item -ItemType Directory -Force "$folder/Localization")
Copy-Item "$root/Mod/bin/Release/netstandard2.1/PowerOfMusic.dll" $dll
Copy-Item "$root/Mod/manifest.xml" $folder
foreach($lang in 'zh','en'){Copy-Item "$root/Mod/Localization/$lang.csv" "$folder/Localization"}
foreach($lang in 'zh','en'){
    $lines=Get-Content "$folder/Localization/$lang.csv"
    foreach($i in 1..14){
        foreach($suffix in '','d','l'){
            if(@($lines -match "^power_of_music_cassette$i$suffix,\S").Count -ne 1){throw "$lang cassette$i$suffix"}
        }
    }
    foreach($n in 3,6,10){
        if(@($lines -match "^power_of_music_cost_$n,.* $n ").Count -ne 1){throw "$lang cost $n"}
    }
    foreach($key in 'title','tape','cooldown_0','cooldown_1','cooldown_2','ready','active','night','reserved','cooling','low','missing','supply','complete','pending','joined','no_customer'){
        if(@($lines -match "^power_of_music_$key,\S").Count -ne 1){throw "$lang $key"}
    }
    if($lines -notmatch '^power_of_music_\w+,\S'){throw "$lang malformed localization"}
}
if(@(Get-ChildItem $folder -File -Recurse -Force).Count -ne 4){throw 'Unexpected package files'}
foreach($n in 'UnityEngine.CoreModule','0Harmony','DseCecil','Assembly-CSharp'){
    [void][Reflection.Assembly]::LoadFrom("$lib/$n.dll")
}
# Supply the installed Managed assembly names without launching Unity.
$names=[ModLoader].GetField('gameAssemblyNames','NonPublic,Static').GetValue($null)
Get-ChildItem $lib -Filter '*.dll' -Recurse | ForEach-Object {[void]$names.Add($_.BaseName)}
$result=[ModScanner]::Scan([string[]]@($dll),[string[]]@('PowerOfMusic'),$folder,$true)
$result|Format-List MethodsScanned,Refused,Capabilities,Error
if($result.Error -or $result.Refused -or $result.Capabilities.Count){throw $result.FormatFindings(5)}
$game=[DseCecil.AssemblyDefinition]::ReadAssembly("$lib/Assembly-CSharp.dll").MainModule
$factory=$game.GetType('MachineCassettePlayer').Methods | Where-Object Name -eq CassettePlayer
if(!$factory.IsStatic -or $factory.Parameters.Count -ne 0 -or $factory.ReturnType.Name -ne 'GameItem'){throw 'CassettePlayer changed'}
$mod=[DseCecil.AssemblyDefinition]::ReadAssembly($dll)
try {
    # Resolve every declared Harmony target against the installed game without loading a save.
    $targets=0
    foreach($type in $mod.MainModule.GetTypes()){
        foreach($patch in $type.CustomAttributes){
            if($patch.AttributeType.Name -ne 'HarmonyPatch' -or !$patch.HasConstructorArguments){continue}
            $argsList=$patch.ConstructorArguments
            $owner=$game.GetType($argsList[0].Value.FullName)
            $method=$argsList[1].Value
            $methods=@($owner.Methods | Where-Object Name -eq $method)
            if($argsList.Count -eq 3){
                $signature=($argsList[2].Value.Value.FullName -join ',')
                $methods=@($methods | Where-Object {($_.Parameters.ParameterType.FullName -join ',') -eq $signature})
            }
            if($methods.Count -ne 1){throw "Unresolved $owner.$method"}
            foreach($hook in $type.Methods | Where-Object Name -in Prefix,Postfix,Finalizer){
                foreach($param in $hook.Parameters){
                    if($param.Name -eq '__state'){continue}
                    $expectedType=switch($param.Name){
                        '__instance' {$owner.FullName}
                        '__result' {$methods[0].ReturnType.FullName}
                        default {($methods[0].Parameters|Where-Object Name -eq $param.Name).ParameterType.FullName}
                    }
                    if(!$expectedType -or $param.ParameterType.FullName.TrimEnd('&') -ne $expectedType){
                        throw "$method binding $($param.Name) expected $expectedType"
                    }
                }
            }
            $targets++
        }
    }
    foreach($name in 'OfferMarkup','DemandBuyingDiscount'){
        $methods=@($game.GetType('BargainUIManager').Methods|Where-Object Name -eq $name)
        if($methods.Count -ne 1 -or @($methods[0].Body.Instructions|Where-Object {$_.OpCode.Name -eq 'ldfld' -and $_.Operand.FullName -eq 'System.Boolean StoreClient::staysAfterFailedBargain'}).Count -ne 1){throw "$name branch changed"}
        $targets++
    }
    $failed=$game.GetType('InspectionUIManager').Methods|Where-Object Name -eq OnConfrontFailed
    if(@($failed.Body.Instructions|Where-Object {$_.Operand.FullName -eq 'System.Void StoreReputation::ModReputation(System.String,System.Int32,System.Boolean)'}).Count -ne 1){throw 'Confront penalty changed'}
    "Validated $targets game methods"

    $refs=$mod.MainModule.AssemblyReferences.Name
    $allowed='netstandard','Assembly-CSharp','0Harmony','UnityEngine.CoreModule','Unity.TextMeshPro','UnityEngine.InputLegacyModule','UnityEngine.UI'
    if($refs | Where-Object {$_ -notin $allowed}){throw 'Unexpected dependency'}
    $calls=$mod.MainModule.GetTypes().Methods.Body.Instructions.Operand | Where-Object {$_ -is [DseCecil.MethodReference]}
    if($calls.Name -match '^(Accept|Expel|DrawPower|Play|Pause|Stop|MoveItem)$'){throw 'Unexpected side effect'}
    "References: $refs"
} finally {$mod.Dispose()}
$version=([xml](Get-Content "$folder/manifest.xml" -Raw)).Manifest.ModVersion
$zip="$root/artifacts/PowerOfMusic-$version-candidate.zip"
Compress-Archive -Path $folder -DestinationPath $zip -Force
$archive=[IO.Compression.ZipFile]::OpenRead($zip)
try {
    $expected='manifest.xml','PowerOfMusic.dll','Localization/en.csv','Localization/zh.csv' | ForEach-Object {"power_of_music/$_"}
    if(Compare-Object $expected $archive.Entries.FullName -CaseSensitive){throw 'Unexpected ZIP entries'}
} finally {$archive.Dispose()}
(Get-FileHash $zip).Hash
