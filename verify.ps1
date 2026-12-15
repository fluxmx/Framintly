param([switch]$Publish)
$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
. .\tools\activate.ps1
if($Publish){
 .\build.ps1
 $exe='dist/win-x64/Framintly.exe'
}else{
 dotnet build src/PhotoSelectCross.csproj -c Release -r win-x64 --source "$pwd/tools/feed" -v:q
 if($LASTEXITCODE){throw "compile failed"}
 $exe="src/bin/Release/net10.0/win-x64/Framintly.exe"
}
$p=Start-Process -FilePath $exe -WorkingDirectory $PSScriptRoot -WindowStyle Hidden -ArgumentList '--verify',"$PSScriptRoot\tests" -PassThru
if(!$p.WaitForExit(60000)){throw "Test process still running $($p.Id)"}
$last=Get-ChildItem tests/run-* -Directory|Sort-Object CreationTime -Descending|Select-Object -First 1
$last.FullName
Get-ChildItem $last.FullName -File -Filter *.log|Get-Content
if(Test-Path "$last/checks.txt"){Get-Content "$last/checks.txt"}
if($p.ExitCode -or !(Select-String -Path "$last/checks.txt" -Pattern '^TOTAL')){throw "Failed verification $($p.ExitCode)"}

