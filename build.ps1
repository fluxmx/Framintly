param([string]$rid="win-x64")
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
. "$PSScriptRoot/tools/activate.ps1"
cargo build --release --offline --manifest-path native/Cargo.toml
if($LASTEXITCODE){throw "Native failed"}
dotnet publish src/PhotoSelectCross.csproj -r $rid -c Release --self-contained true -o "dist/$rid" --source "$PSScriptRoot/tools/feed" -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None
if($LASTEXITCODE){throw "Build failed"}


