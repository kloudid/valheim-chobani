# Windows build using the inbox .NET Framework compiler, with no SDK requirement.
param([string]$ValheimDir = 'F:\SteamLibrary\steamapps\common\Valheim')
$ErrorActionPreference = 'Stop'
$cache = Join-Path $PSScriptRoot '..\.deps'
$managed = Join-Path $ValheimDir 'valheim_Data\Managed'
if (!(Test-Path "$managed\assembly_valheim.dll")) { throw 'Pass -ValheimDir pointing to the game folder.' }
New-Item -ItemType Directory -Force $cache, "$PSScriptRoot\bin" | Out-Null

function Get-BuildReference($name, $url, $file) {
    $dir = Join-Path $cache $name
    if (!(Test-Path "$dir\$file")) {
        Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile "$dir.zip"
        Expand-Archive -LiteralPath "$dir.zip" -DestinationPath $dir -Force
    }
    (Resolve-Path "$dir\$file").Path
}

$core = Get-BuildReference b 'https://thunderstore.io/package/download/denikson/BepInExPack_Valheim/5.4.2333/' 'BepInExPack_Valheim\BepInEx\core'
$jotunn = Get-BuildReference j 'https://api.nuget.org/v3-flatcontainer/jotunnlib/2.30.3/jotunnlib.2.30.3.nupkg' 'lib\net462\Jotunn.dll'
$fx = Get-BuildReference f 'https://api.nuget.org/v3-flatcontainer/microsoft.netframework.referenceassemblies.net472/1.0.3/microsoft.netframework.referenceassemblies.net472.1.0.3.nupkg' 'build\.NETFramework\v4.7.2'
$references = @("$fx\mscorlib.dll","$fx\System.dll","$fx\System.Core.dll","$managed\netstandard.dll",
    "$core\BepInEx.dll","$core\0Harmony.dll","$managed\Unity.TextMeshPro.dll",$jotunn) +
    (Get-ChildItem "$managed\UnityEngine*.dll","$managed\assembly_*.dll","$managed\SoftReferenceableAssets.dll").FullName
$options = $references | ForEach-Object { "/reference:$_" }
$options += Get-ChildItem "$PSScriptRoot\Art\*9mm.png" | ForEach-Object { "/resource:$($_.FullName),$($_.Name)" }
foreach ($name in 'Ironwatch','Ammo556') {
    $options += "/resource:$PSScriptRoot\Art\Carbines\$name.png,$name.png"
}
$options += "/resource:$PSScriptRoot\Art\Shields\Nightguard.png,Nightguard.png"
foreach ($slot in 'Helmet','Chest','Legs') {
    $options += "/resource:$PSScriptRoot\Art\RiotArmor\Nightguard$slot.png,Nightguard$slot.png"
}
$dll = "$PSScriptRoot\bin\AllTheGunz.dll"
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:library /nostdlib /noconfig /optimize+ "/out:$dll" $options (Get-ChildItem "$PSScriptRoot\src\*.cs").FullName
if ($LASTEXITCODE) { throw 'Compilation failed' }
Write-Output "Built $dll"
