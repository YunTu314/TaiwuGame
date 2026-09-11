$ErrorActionPreference = 'Stop'

$repositoryRoot = Split-Path -Parent $PSScriptRoot
$gameProject = Join-Path $repositoryRoot 'game'
$localGodot = Join-Path $repositoryRoot '.tools\godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe'
$localDotnet = Join-Path $repositoryRoot '.tools\dotnet'

if (Test-Path -LiteralPath $localDotnet) {
    $env:DOTNET_ROOT = $localDotnet
    $env:PATH = "$localDotnet;$env:PATH"
}

if (Test-Path -LiteralPath $localGodot) {
    & $localGodot --path $gameProject
    exit $LASTEXITCODE
}

$systemGodot = Get-Command godot -ErrorAction SilentlyContinue
if ($null -eq $systemGodot) {
    $systemGodot = Get-Command godot4 -ErrorAction SilentlyContinue
}

if ($null -eq $systemGodot) {
    throw '没有找到 Godot。请安装 Godot 4.7.2 .NET，或将便携版本放入 .tools/godot。'
}

& $systemGodot.Source --path $gameProject
exit $LASTEXITCODE

