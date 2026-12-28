<#
.SYNOPSIS
    Runs the Postman API tests with Newman against a fresh copy of the app and its own test database.

.DESCRIPTION
    1. Deletes the API test database (ArtGalleryDb_ApiTests) so every run starts from a known state.
    2. Starts ArtGallery.Web on http://localhost:5090 connected to that database
       (the app creates the tables, the roles and the seeded admin on startup).
    3. Runs the main collection and the data-driven registration collection with Newman.
    4. Stops the app and writes the reports to postman/results/.

    Requirements: .NET 10 SDK, SQL Server LocalDB, Node.js, and Newman:
        npm install -g newman newman-reporter-htmlextra

.EXAMPLE
    cd D:\Proekti\skit_pt3\ArtGallery.Tests\postman
    .\run-api-tests.ps1

.EXAMPLE
    .\run-api-tests.ps1 -KeepDatabase     # don't delete the test database at the start
#>
param(
    [int]$Port = 5090,
    [string]$DatabaseName = "ArtGalleryDb_ApiTests",
    [switch]$KeepDatabase
)

$ErrorActionPreference = "Stop"
$here = $PSScriptRoot
$webProject = Resolve-Path (Join-Path $here "..\..\ArtGallery\ArtGallery.Web\ArtGallery.Web.csproj")
$resultsDir = Join-Path $here "results"
$baseUrl = "http://localhost:$Port"
$server = "(localdb)\MSSQLLocalDB"
$connectionString = "Server=$server;Database=$DatabaseName;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"

function Write-Step($text) { Write-Host "`n==> $text" -ForegroundColor Cyan }

# ---------- Checks ----------
if (-not (Get-Command newman -ErrorAction SilentlyContinue)) {
    throw "Newman is not installed. Run: npm install -g newman newman-reporter-htmlextra"
}
$hasHtmlExtra = (npm ls -g newman-reporter-htmlextra 2>$null | Select-String "newman-reporter-htmlextra") -ne $null
$reporters = if ($hasHtmlExtra) { "cli,junit,htmlextra" } else { "cli,junit" }
if (-not $hasHtmlExtra) { Write-Host "Tip: npm install -g newman-reporter-htmlextra for an HTML report." -ForegroundColor Yellow }

New-Item -ItemType Directory -Force -Path $resultsDir | Out-Null

# ---------- 1. Fresh database ----------
if (-not $KeepDatabase) {
    Write-Step "Deleting the test database $DatabaseName (if it exists)"
    $dropSql = "IF DB_ID(N'$DatabaseName') IS NOT NULL BEGIN ALTER DATABASE [$DatabaseName] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$DatabaseName]; END"
    $dropped = $false
    try {
        # Works in Windows PowerShell 5.1 (System.Data.SqlClient is part of .NET Framework).
        $connection = New-Object System.Data.SqlClient.SqlConnection "Server=$server;Database=master;Trusted_Connection=True;TrustServerCertificate=True"
        $connection.Open()
        $command = $connection.CreateCommand()
        $command.CommandText = $dropSql
        [void]$command.ExecuteNonQuery()
        $connection.Close()
        $dropped = $true
    } catch {
        if (Get-Command sqlcmd -ErrorAction SilentlyContinue) {
            sqlcmd -S $server -d master -Q $dropSql -b
            $dropped = ($LASTEXITCODE -eq 0)
        }
    }
    if ($dropped) { Write-Host "Done." }
    else { Write-Host "Could not delete the database (run the script in Windows PowerShell, or install sqlcmd). Continuing - the tests create their own data, so they still work." -ForegroundColor Yellow }
}

# ---------- 2. Start the app ----------
Write-Step "Starting ArtGallery.Web on $baseUrl"
$env:ASPNETCORE_ENVIRONMENT = "Development"      # seeds the admin from appsettings.Development.json
$env:ASPNETCORE_URLS = $baseUrl
$env:ConnectionStrings__DefaultConnection = $connectionString
$logFile = Join-Path $resultsDir "app.log"
$app = Start-Process dotnet -ArgumentList "run --project `"$webProject`" --no-launch-profile" `
    -PassThru -NoNewWindow -RedirectStandardOutput $logFile -RedirectStandardError (Join-Path $resultsDir "app-errors.log")

$exitCode = 1
try {
    $ready = $false
    for ($i = 0; $i -lt 90; $i++) {
        Start-Sleep -Seconds 2
        if ($app.HasExited) { throw "The app stopped while starting. See $logFile (is it already running from Rider? Stop it first)." }
        try {
            $response = Invoke-WebRequest "$baseUrl/api/artworks" -UseBasicParsing -TimeoutSec 5
            if ($response.StatusCode -eq 200) { $ready = $true; break }
        } catch { }
    }
    if (-not $ready) { throw "The app did not start within 3 minutes. See $logFile." }
    Write-Host "The app is running."

    # ---------- 3. Run the collections ----------
    $environment = Join-Path $here "environments\Testing.postman_environment.json"
    (Get-Content $environment -Raw) -replace "http://localhost:\d+", $baseUrl | Set-Content (Join-Path $resultsDir "environment.json")
    $environment = Join-Path $resultsDir "environment.json"

    Write-Step "Running the main collection"
    newman run (Join-Path $here "ArtGallery.postman_collection.json") -e $environment -r $reporters `
        --reporter-junit-export (Join-Path $resultsDir "api-tests.xml") `
        --reporter-htmlextra-export (Join-Path $resultsDir "api-tests.html") `
        --reporter-htmlextra-title "ArtGallery API tests"
    $mainExit = $LASTEXITCODE

    Write-Step "Running the data-driven registration tests"
    newman run (Join-Path $here "ArtGallery.validation.postman_collection.json") -e $environment `
        -d (Join-Path $here "data\registration-cases.json") -r $reporters `
        --reporter-junit-export (Join-Path $resultsDir "registration-tests.xml") `
        --reporter-htmlextra-export (Join-Path $resultsDir "registration-tests.html") `
        --reporter-htmlextra-title "ArtGallery registration validation"
    $validationExit = $LASTEXITCODE

    $exitCode = [Math]::Max($mainExit, $validationExit)
}
finally {
    # ---------- 4. Stop the app ----------
    Write-Step "Stopping the app"
    if (-not $app.HasExited) { taskkill /PID $app.Id /T /F | Out-Null }
    Remove-Item Env:ASPNETCORE_URLS, Env:ASPNETCORE_ENVIRONMENT, Env:ConnectionStrings__DefaultConnection -ErrorAction SilentlyContinue
}

if ($exitCode -eq 0) { Write-Host "`nAll API tests passed. Reports: $resultsDir" -ForegroundColor Green }
else { Write-Host "`nSome API tests failed. Reports: $resultsDir" -ForegroundColor Red }
exit $exitCode
