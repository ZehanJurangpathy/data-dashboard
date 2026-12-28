[CmdletBinding()]
param(
    [ValidateRange(1, 65535)]
    [int]$ApiPort = 5000,

    [ValidateRange(1, 65535)]
    [int]$UiPort = 5173,

    [ValidateRange(1, 300)]
    [int]$StartupTimeoutSeconds = 90,

    [switch]$BypassViteLock
)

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

function Receive-StartupOutput {
    param(
        [Parameter(Mandatory = $true)]
        [System.Management.Automation.Job]$Job,

        [Parameter(Mandatory = $true)]
        [AllowEmptyCollection()]
        [AllowEmptyString()]
        [System.Collections.Generic.List[string]]$Buffer
    )

    $messages = @(Receive-Job -Job $Job -ErrorAction Continue)
    foreach ($message in $messages) {
        $line = [string]$message
        $Buffer.Add($line)
        Write-Host $line
    }
}

function Assert-ProcessRunning {
    param(
        [Parameter(Mandatory = $true)]
        [System.Management.Automation.Job]$Job,

        [Parameter(Mandatory = $true)]
        [string]$Label,

        [Parameter(Mandatory = $true)]
        [AllowEmptyCollection()]
        [AllowEmptyString()]
        [System.Collections.Generic.List[string]]$Output
    )

    if ($Job.State -in @("Completed", "Failed", "Stopped")) {
        $details = if ($Output.Count -gt 0) {
            $Output -join [Environment]::NewLine
        }
        else {
            "The process exited without writing diagnostic output."
        }

        throw "$Label exited unexpectedly (job state: $($Job.State)). Output:`n$details"
    }
}

function Test-HttpEndpoint {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Uri
    )

    try {
        $response = Invoke-WebRequest -UseBasicParsing -Uri $Uri -TimeoutSec 2
        return $response.StatusCode -eq 200
    }
    catch {
        return $false
    }
}

$apiJob = $null
$uiJob = $null
$apiOutput = [System.Collections.Generic.List[string]]::new()
$uiOutput = [System.Collections.Generic.List[string]]::new()

try {
    $apiJob = Start-Job -Name "DataDashboard.Api" -ScriptBlock {
        param($project, $port)
        $ErrorActionPreference = "Continue"
        dotnet run --project $project --urls "http://localhost:$port" 2>&1 |
            ForEach-Object { $_.ToString() }
        if ($LASTEXITCODE -ne 0) {
            exit $LASTEXITCODE
        }
    } -ArgumentList $apiProject, $ApiPort

    $uiJob = Start-Job -Name "DataDashboard.UI" -ScriptBlock {
        param($directory, $apiPort, $uiPort, $bypassViteLock)
        Set-Location $directory
        $env:VITE_API_PROXY_TARGET = "http://localhost:$apiPort"
        $ErrorActionPreference = "Continue"
        $viteArguments = @("--host", "127.0.0.1", "--port", "$uiPort", "--strictPort")
        if ($bypassViteLock) {
            $viteArguments += "--bypass-lock"
        }

        npm.cmd run dev -- $viteArguments 2>&1 |
            ForEach-Object { $_.ToString() }
        if ($LASTEXITCODE -ne 0) {
            exit $LASTEXITCODE
        }
    } -ArgumentList $uiDirectory, $ApiPort, $UiPort, [bool]$BypassViteLock

    Write-Host "Starting Data.Dashboard.Api at http://localhost:$ApiPort"
    Write-Host "Starting Data.Dashboard.UI at http://127.0.0.1:$UiPort"
    Write-Host "Waiting for both endpoints to become ready..."

    $apiReady = $false
    $uiReady = $false
    $startupDeadline = [DateTime]::UtcNow.AddSeconds($StartupTimeoutSeconds)

    while (-not ($apiReady -and $uiReady)) {
        Receive-StartupOutput -Job $apiJob -Buffer $apiOutput
        Receive-StartupOutput -Job $uiJob -Buffer $uiOutput
        Assert-ProcessRunning -Job $apiJob -Label "Data.Dashboard.Api" -Output $apiOutput
        Assert-ProcessRunning -Job $uiJob -Label "Data.Dashboard.UI" -Output $uiOutput

        if (-not $apiReady) {
            $apiReady = Test-HttpEndpoint -Uri "http://localhost:$ApiPort/health"
        }

        if (-not $uiReady) {
            $uiReady = Test-HttpEndpoint -Uri "http://127.0.0.1:$UiPort/"
        }

        if ([DateTime]::UtcNow -ge $startupDeadline) {
            throw "Startup timed out after $StartupTimeoutSeconds seconds. API ready: $apiReady; UI ready: $uiReady."
        }

        if (-not ($apiReady -and $uiReady)) {
            Start-Sleep -Seconds 1
        }
    }

    Write-Host "Both applications are ready. Open http://127.0.0.1:$UiPort/"
    Write-Host "Press Ctrl+C to stop both applications."

    while ($true) {
        Receive-StartupOutput -Job $apiJob -Buffer $apiOutput
        Receive-StartupOutput -Job $uiJob -Buffer $uiOutput
        Assert-ProcessRunning -Job $apiJob -Label "Data.Dashboard.Api" -Output $apiOutput
        Assert-ProcessRunning -Job $uiJob -Label "Data.Dashboard.UI" -Output $uiOutput
        Start-Sleep -Seconds 1
    }
}
finally {
    $jobs = @($apiJob, $uiJob) | Where-Object { $null -ne $_ }
    if ($jobs.Count -gt 0) {
        Stop-Job -Job $jobs -ErrorAction SilentlyContinue
        Remove-Job -Job $jobs -Force -ErrorAction SilentlyContinue
    }
}
