$env:CARGO_HOME=Join-Path $PSScriptRoot 'cargo'
$env:RUSTUP_HOME=Join-Path $PSScriptRoot 'rustup'
$env:Path="$env:CARGO_HOME\bin;$env:Path"

