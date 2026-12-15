$env:DOTNET_CLI_HOME="$(Split-Path $PSScriptRoot)/tools/cli"
$env:DOTNET_CLI_TELEMETRY_OPTOUT="1"
$env:DOTNET_NOLOGO="1"
$env:NUGET_PACKAGES="$(Split-Path $PSScriptRoot)/tools/packages"
$env:DOTNET_ROOT="$(Split-Path $PSScriptRoot)/tools/dotnet"
$env:Path="$env:DOTNET_ROOT;$env:Path"
. "$PSScriptRoot/rust/env.ps1"

