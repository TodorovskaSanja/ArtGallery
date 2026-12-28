<#
.SYNOPSIS
    Runs the JMeter performance test against a fresh copy of the app and creates the HTML report.

.DESCRIPTION
    1. Deletes the performance test database (ArtGalleryDb_PerfTests), so every run starts with the same data.
    2. Builds and starts ArtGallery.Web in Release mode, Production environment, on http://localhost:5091
       (logging reduced to warnings, so console logging doesn't slow the app down).
    3. Runs ArtGallery.jmx in JMeter's command-line (non-GUI) mode with the chosen load profile.
    4. Stops the app and writes the results and the HTML dashboard to jmeter/results/<profile>-<time>/.

    Profiles (virtual users = website visitors + API readers + shoppers):
      smoke   2 + 2 + 1    ramp-up 10 s,  1 min    does the script work at all?
      load    20 + 20 + 10 ramp-up 60 s,  5 min    the expected normal load
      stress  80 + 80 + 40 ramp-up 120 s, 5 min    well above normal: where does it start to fail?
      spike   60 + 60 + 30 ramp-up 5 s,   2 min    a sudden burst of users
      soak    20 + 20 + 10 ramp-up 60 s,  30 min   normal load for a long time (memory leaks, slowdowns)

    Requirements: .NET 10 SDK, SQL Server LocalDB, Java 17+ and Apache JMeter 5.6+
    (jmeter.bat on the PATH, or pass -JMeterHome C:\tools\apache-jmeter-5.6.3).

.EXAMPLE
    cd D:\Proekti\skit_pt3\ArtGallery.Tests\jmeter
    .\run-performance-tests.ps1 -Profile smoke

.EXAMPLE
    .\run-performance-tests.ps1 -Profile load -MaxResponseMs 1000      # stricter SLA

.EXAMPLE
    .\run-performance-tests.ps1 -Profile stress -UseRunningApp -Port 5080   # against an app you started yourself
#>
param(
    [ValidateSet("smoke", "load", "stress", "spike", "soak")]
    [Alias("Profile")]
    [string]$TestProfile = "smoke",
    [int]$Port = 5091,
    [int]$MaxResponseMs = 2000,
    [int]$ThinkTimeMs = 1000,
    [string]$JMeterHome = $env:JMETER_HOME,
    [string]$DatabaseName = "ArtGalleryDb_PerfTests",
    [switch]$UseRunningApp,
    [switch]$KeepDatabase
)

$ErrorActionPreference = "Stop"
$here = $PSScriptRoot

$profiles = @{
    smoke  = @{ webUsers = 2;  apiUsers = 2;  shoppers = 1;  rampUp = 10;  duration = 60 }
    load   = @{ webUsers = 20; apiUsers = 20; shoppers = 10; rampUp = 60;  duration = 300 }
    stress = @{ webUsers = 80; apiUsers = 80; shoppers = 40; rampUp = 120; duration = 300 }
    spike  = @{ webUsers = 60; apiUsers = 60; shoppers = 30; rampUp = 5;   duration = 120 }
    soak   = @{ webUsers = 20; apiUsers = 20; shoppers = 10; rampUp = 60;  duration = 1800 }
}
$settings = $profiles[$TestProfile]

function Write-Step($text) { Write-Host "`n==> $text" -ForegroundColor Cyan }

# ---------- Find JMeter ----------
# Also read JMETER_HOME straight from the user / system settings, so a variable created after this
# PowerShell window was opened still works.
if (-not $JMeterHome) {
    $JMeterHome = [Environment]::GetEnvironmentVariable("JMETER_HOME", "User")
    if (-not $JMeterHome) { $JMeterHome = [Environment]::GetEnvironmentVariable("JMETER_HOME", "Machine") }
}

$jmeter = $null
if ($JMeterHome) {
    $JMeterHome = $JMeterHome.Trim().Trim('"').TrimEnd('\')
    # Accept both the JMeter folder and its bin folder, and the common "folder inside a folder" after unzipping.
    $candidates = @(
        (Join-Path $JMeterHome "bin\jmeter.bat"),
        (Join-Path $JMeterHome "jmeter.bat"),
        (Join-Path $JMeterHome "$(Split-Path $JMeterHome -Leaf)\bin\jmeter.bat")
    )
    $jmeter = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $jmeter) {
        throw "JMeter not found in '$JMeterHome'. Checked:`n  $($candidates -join "`n  ")`nJMETER_HOME must be the folder that contains the 'bin' folder with jmeter.bat."
    }
} else {
    $jmeter = (Get-Command jmeter.bat, jmeter -ErrorAction SilentlyContinue | Select-Object -First 1).Source
    if (-not $jmeter) {
        throw "JMeter not found. Set JMETER_HOME to the JMeter folder (e.g. D:\Program Files\apache-jmeter-5.6.3), add its bin folder to the PATH, or pass -JMeterHome <folder>."
    }
}
Write-Host "Using JMeter: $jmeter"

$runName = "$TestProfile-$(Get-Date -Format 'yyyyMMdd-HHmmss')"
$runDir = Join-Path $here "results\$runName"
New-Item -ItemType Directory -Force -Path $runDir | Out-Null
$baseUrl = "http://localhost:$Port"
$server = "(localdb)\MSSQLLocalDB"
$app = $null

try {
    if (-not $UseRunningApp) {
        # ---------- 1. Fresh database ----------
        if (-not $KeepDatabase) {
            Write-Step "Deleting the test database $DatabaseName (if it exists)"
            $dropSql = "IF DB_ID(N'$DatabaseName') IS NOT NULL BEGIN ALTER DATABASE [$DatabaseName] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$DatabaseName]; END"
            try {
                $connection = New-Object System.Data.SqlClient.SqlConnection "Server=$server;Database=master;Trusted_Connection=True;TrustServerCertificate=True"
                $connection.Open()
                $command = $connection.CreateCommand()
                $command.CommandText = $dropSql
                [void]$command.ExecuteNonQuery()
                $connection.Close()
                Write-Host "Done."
            } catch {
                if (Get-Command sqlcmd -ErrorAction SilentlyContinue) { sqlcmd -S $server -d master -Q $dropSql -b }
                else { Write-Host "Could not delete the database (use Windows PowerShell or install sqlcmd). Continuing with the existing data." -ForegroundColor Yellow }
            }
        }

        # ---------- 2. Start the app (Release, Production) ----------
        Write-Step "Building and starting ArtGallery.Web (Release) on $baseUrl"
        $webProject = Resolve-Path (Join-Path $here "..\..\ArtGallery\ArtGallery.Web\ArtGallery.Web.csproj")
        $env:ASPNETCORE_ENVIRONMENT = "Production"
        $env:ASPNETCORE_URLS = $baseUrl
        $env:ConnectionStrings__DefaultConnection = "Server=$server;Database=$DatabaseName;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
        $env:Logging__LogLevel__Default = "Warning"
        $env:Logging__LogLevel__Microsoft = "Warning"

        $app = Start-Process dotnet -ArgumentList "run -c Release --project `"$webProject`" --no-launch-profile" `
            -PassThru -NoNewWindow -RedirectStandardOutput (Join-Path $runDir "app.log") -RedirectStandardError (Join-Path $runDir "app-errors.log")

        $ready = $false
        for ($i = 0; $i -lt 120; $i++) {
            Start-Sleep -Seconds 2
            if ($app.HasExited) { throw "The app stopped while starting. See $runDir\app-errors.log (is it already running from Rider? Stop it first)." }
            try {
                if ((Invoke-WebRequest "$baseUrl/api/artworks" -UseBasicParsing -TimeoutSec 5).StatusCode -eq 200) { $ready = $true; break }
            } catch { }
        }
        if (-not $ready) { throw "The app did not start within 4 minutes. See $runDir\app.log." }

        # Warm-up: the first requests compile views and queries; they shouldn't count in the results.
        Write-Step "Warming up"
        foreach ($path in "/", "/Artworks", "/Events", "/Artists", "/api/artworks", "/api/events", "/api/artists") {
            try { Invoke-WebRequest "$baseUrl$path" -UseBasicParsing -TimeoutSec 30 | Out-Null } catch { }
        }
    }

    # ---------- 3. Run JMeter ----------
    $users = $settings.webUsers + $settings.apiUsers + $settings.shoppers
    Write-Step "Running the '$TestProfile' profile: $users virtual users ($($settings.webUsers) web, $($settings.apiUsers) API, $($settings.shoppers) shoppers), ramp-up $($settings.rampUp) s, $($settings.duration) s"

    & $jmeter -n -t (Join-Path $here "ArtGallery.jmx") `
        -l (Join-Path $runDir "results.jtl") -j (Join-Path $runDir "jmeter.log") `
        -e -o (Join-Path $runDir "report") `
        "-Jhost=localhost" "-Jport=$Port" "-Jprotocol=http" `
        "-JwebUsers=$($settings.webUsers)" "-JapiUsers=$($settings.apiUsers)" "-Jshoppers=$($settings.shoppers)" `
        "-JrampUp=$($settings.rampUp)" "-Jduration=$($settings.duration)" `
        "-JthinkTimeMs=$ThinkTimeMs" "-JmaxResponseMs=$MaxResponseMs" `
        "-Jjmeter.reportgenerator.apdex_satisfied_threshold=500" `
        "-Jjmeter.reportgenerator.apdex_tolerated_threshold=1500" `
        "-Jjmeter.reportgenerator.report_title=ArtGallery - $TestProfile test" `
        "-Jjmeter.reportgenerator.overall_granularity=10000"
    $exitCode = $LASTEXITCODE
}
finally {
    # ---------- 4. Stop the app ----------
    if ($app -and -not $app.HasExited) {
        Write-Step "Stopping the app"
        taskkill /PID $app.Id /T /F | Out-Null
    }
    Remove-Item Env:ASPNETCORE_URLS, Env:ASPNETCORE_ENVIRONMENT, Env:ConnectionStrings__DefaultConnection, `
        Env:Logging__LogLevel__Default, Env:Logging__LogLevel__Microsoft -ErrorAction SilentlyContinue
}

$report = Join-Path $runDir "report\index.html"
if (Test-Path $report) {
    Write-Host "`nHTML report: $report" -ForegroundColor Green
    Start-Process $report
} else {
    Write-Host "`nNo report was created. See $runDir\jmeter.log" -ForegroundColor Red
}
exit $exitCode
