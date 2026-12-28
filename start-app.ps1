[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$apiProject = Join-Path $root "Api\Data.Dashboard.Api\Data.Dashboard.Api.csproj"
$uiDirectory = Join-Path $root "UI"

if (-not (Test-Path $apiProject)) {
    throw "API project not found: $apiProject"
}

if (-not (Test-Path (Join-Path $uiDirectory "package.json"))) {
    throw "UI package not found: $(Join-Path $uiDirectory 'package.json')"
}

$apiJob = Start-Job -Name "DataDashboard.Api" -ScriptBlock {
    param($project)
    dotnet run --project $project --urls "http://localhost:5000"
} -ArgumentList $apiProject

$uiJob = Start-Job -Name "DataDashboard.UI" -ScriptBlock {
    param($directory)
    Set-Location $directory
    $env:VITE_API_PROXY_TARGET = "http://localhost:5000"
    npm.cmd run dev -- --host 127.0.0.1 --port 5173
} -ArgumentList $uiDirectory

Write-Host "Starting Data.Dashboard.Api at http://localhost:5000"
Write-Host "Starting Data.Dashboard.UI at http://localhost:5173"
Write-Host "Press Ctrl+C to stop both applications."

try {
    while ($true) {
        Receive-Job -Job $apiJob
        Receive-Job -Job $uiJob
        Start-Sleep -Seconds 1

        if ($apiJob.State -in @("Completed", "Failed")) {
            throw "API process ended unexpectedly. Output: $(Receive-Job -Job $apiJob -Keep | Out-String)"
        }

        if ($uiJob.State -in @("Completed", "Failed")) {
            throw "UI process ended unexpectedly. Output: $(Receive-Job -Job $uiJob -Keep | Out-String)"
        }
    }
}
finally {
    Stop-Job -Job $apiJob, $uiJob -ErrorAction SilentlyContinue
    Remove-Job -Job $apiJob, $uiJob -Force -ErrorAction SilentlyContinue
}
