<#
.SYNOPSIS
    Builds the solution once, then starts the receiver (Blazor) and the sender (CsvImport),
    each in its own window so their logs stay readable.
.EXAMPLE
    .\run.ps1                  # receiver first, then sender
.EXAMPLE
    .\run.ps1 -SenderFirst     # sender first, to watch it retry until the receiver is up
#>
param(
    [switch]$SenderFirst,
    [int]$DelaySeconds = 8,
    [switch]$NoBrowser
)

$ErrorActionPreference = 'Stop'
$solution = Join-Path $PSScriptRoot 'PathDriftBlazor\PathDriftBlazor.slnx'
$receiver = Join-Path $PSScriptRoot 'PathDriftBlazor\PathDriftBlazor\PathDriftBlazor'
$sender   = Join-Path $PSScriptRoot 'PathDriftBlazor\PathDriftBlazor\PathDrift.CsvImport'

# Build once up front: two 'dotnet run's building the shared Contracts project at the
# same time can fight over the same output files.
dotnet build $solution
if ($LASTEXITCODE -ne 0) { throw 'Build failed; not starting the services.' }

function Start-AppWindow([string]$Title, [string]$Project, [string]$LaunchProfile) {
    $command = "`$Host.UI.RawUI.WindowTitle = '$Title'; dotnet run --no-build --project '$Project' --launch-profile $LaunchProfile"
    Start-Process powershell -ArgumentList '-NoExit', '-Command', $command | Out-Null
    Write-Host "Started $Title"
}

if ($SenderFirst) {
    Start-AppWindow 'PathDrift sender (CsvImport)' $sender 'http'
    Write-Host "Waiting $DelaySeconds s before starting the receiver, so you can watch the sender retry..."
    Start-Sleep -Seconds $DelaySeconds
    Start-AppWindow 'PathDrift receiver (Blazor)' $receiver 'https'
}
else {
    Start-AppWindow 'PathDrift receiver (Blazor)' $receiver 'https'
    Start-AppWindow 'PathDrift sender (CsvImport)' $sender 'http'
}

if (-not $NoBrowser) {
    Start-Sleep -Seconds 5
    Start-Process 'https://localhost:7120'
}

Write-Host ''
Write-Host 'Re-import manually with:  Invoke-RestMethod -Method Post http://localhost:5283/import'
Write-Host 'Close the two service windows (or Ctrl+C in each) to stop them.'
