# Run from any directory. No installation or game-profile writes.
[CmdletBinding()]
param(
    [string]$UnityEditor = $env:UNITY_EDITOR,
    [string]$Blender = $env:BLENDER_EXE,
    [switch]$CheckOnly,
    [switch]$EditorFree
)
$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'Unity'
$version = ((Get-Content "$project\ProjectSettings\ProjectVersion.txt" -First 1) -split ' ')[1]
$manifest = Get-Content "$project\Packages\manifest.json" -Raw | ConvertFrom-Json
if (!$manifest.dependencies.'com.unity.modules.assetbundle') { throw 'AssetBundle module missing' }
foreach ($file in 'BuildAllTheGunz.cs','BlenderImport.cs') {
    if (!(Test-Path -LiteralPath "$project\Assets\Editor\$file")) { throw "Missing $file" }
}
if (!$Blender) {
    $Blender = Get-ChildItem "$env:ProgramFiles\Blender Foundation\Blender *\blender.exe" -ErrorAction SilentlyContinue |
        Sort-Object FullName -Descending | Select-Object -First 1 -ExpandProperty FullName
}
if ($Blender) {
    & $Blender --background --factory-startup --python-exit-code 1 --python "$PSScriptRoot\Art\validate_exports.py"
    if ($LASTEXITCODE) { throw 'Blender export validation failed.' }
} elseif ($CheckOnly -or $EditorFree) {
    throw 'Supply -Blender with the path to blender.exe for export validation.'
} else {
    Write-Warning 'Blender unavailable. Unity will validate the packaged models.'
}
if ($CheckOnly) {
    Write-Output "Project and export checks passed for Unity $version. Unity was not launched."
    return
}
if ($EditorFree) {
    $python = Get-ChildItem -Path "$(Split-Path -Parent $Blender)\*\python\bin\python.exe" |
        Select-Object -First 1 -ExpandProperty FullName
    if (!$python) { throw 'Blender Python was not found.' }
    & $Blender --background --factory-startup --python-exit-code 1 --python "$PSScriptRoot\Art\export_meshes.py"
    if ($LASTEXITCODE) { throw 'FBX conversion failed.' }
    & $python "$PSScriptRoot\Art\pack_bundle.py"
    if ($LASTEXITCODE) { throw 'UnityFS build failed. Check the UnityPy dependency in README.md.' }
    return
}
if (!$UnityEditor) { $UnityEditor = "$env:ProgramFiles\Unity\Hub\Editor\$version\Editor\Unity.exe" }
if (!(Test-Path -LiteralPath $UnityEditor -PathType Leaf)) {
    throw "Unity $version not found. Use -UnityEditor with the full path to Unity.exe."
}
$log = Join-Path $project 'Logs\BuildAssets.log'
New-Item -ItemType Directory -Force "$project\Logs" | Out-Null
Set-Content -LiteralPath $log -Value '' -Encoding ASCII
$arguments = @('-batchmode','-quit','-buildTarget','Win64','-projectPath',('"{0}"' -f $project),
    '-executeMethod','BuildAllTheGunz.Build','-logFile',('"{0}"' -f $log))
$process = Start-Process -FilePath $UnityEditor -ArgumentList $arguments -WindowStyle Hidden -Wait -PassThru
if ($process.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch 'AllTheGunz bundle validated and published' -Quiet)) {
    throw "Unity build failed or did not complete. Check $log"
}
$built = Get-FileHash -LiteralPath "$project\Bundles\allthegunz"
$published = Get-FileHash -LiteralPath "$PSScriptRoot\bin\allthegunz"
if ($built.Hash -ne $published.Hash) { throw 'Published bundle hash mismatch.' }
Write-Output "Verified $($published.Path) SHA256 $($published.Hash)"
