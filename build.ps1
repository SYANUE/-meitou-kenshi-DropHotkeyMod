param(
    [Parameter(Mandatory = $false)]
    [string]$MeitouDir = (Join-Path $PSScriptRoot 'lib')
)

$ErrorActionPreference = 'Stop'
dotnet build (Join-Path $PSScriptRoot 'DropHotkey.csproj') -c Release "-p:MeitouDir=$MeitouDir"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Host "Built: $PSScriptRoot\bin\Release\net11.0\DropHotkey.dll"
