<#
.SYNOPSIS
    Runs mutation testing (Stryker.NET) on the app, using the unit tests in ArtGallery.UnitTests.

.DESCRIPTION
    Stryker makes many small changes ("mutants") to the app's code, e.g. + becomes -, > becomes >=,
    a condition becomes true, and runs the unit tests against each one.
      killed    = at least one test failed: the tests noticed the change (good)
      survived  = all tests still passed: a bug like that would go unnoticed (look at these)
      no coverage = no test runs that code at all
      timeout   = the change made the code hang (counts as detected)
    Mutation score = detected / (all mutants that tests could detect).

    Stryker only reads the code: the app and the tests are not changed.
    The HTML report is written to mutation/results/<target>-<time>/reports/mutation-report.html.

    Requirements: .NET 10 SDK and the Stryker.NET tool. The script installs the tool if it is missing
    (dotnet tool install -g dotnet-stryker).

.PARAMETER Target
    Which project to mutate:
      Service (default) - the business rules (checkout, prices, events, filter, follow...)
      Web               - the controllers (API and MVC)
      Domain            - the DTO conversions (From / ToModel)

.EXAMPLE
    cd D:\Proekti\skit_pt3\ArtGallery.Tests\mutation
    .\run-mutation-tests.ps1

.EXAMPLE
    .\run-mutation-tests.ps1 -Target Web
#>
param(
    [ValidateSet("Service", "Web", "Domain")]
    [string]$Target = "Service"
)

$ErrorActionPreference = "Stop"
$here = $PSScriptRoot
$testProjectDir = Resolve-Path (Join-Path $here "..\ArtGallery.UnitTests")
$config = Join-Path $here "stryker-config.json"
$output = Join-Path $here "results\$($Target.ToLower())-$(Get-Date -Format 'yyyyMMdd-HHmmss')"

# ---------- Stryker.NET ----------
$installed = dotnet tool list -g | Select-String "dotnet-stryker"
if (-not $installed) {
    Write-Host "Installing Stryker.NET (dotnet tool install -g dotnet-stryker)..." -ForegroundColor Cyan
    dotnet tool install -g dotnet-stryker
    if ($LASTEXITCODE -ne 0) { throw "Could not install Stryker.NET." }
}

# ---------- Run ----------
# Stryker runs from the test project's folder and mutates one of the projects it references.
Write-Host "`n==> Mutating ArtGallery.$Target, testing with ArtGallery.UnitTests (this takes a few minutes)" -ForegroundColor Cyan
Push-Location $testProjectDir
try {
    dotnet stryker --config-file "$config" --project "ArtGallery.$Target.csproj" --output "$output"
    $exitCode = $LASTEXITCODE
}
finally {
    Pop-Location
}

$report = Join-Path $output "reports\mutation-report.html"
if (Test-Path $report) {
    Write-Host "`nHTML report: $report" -ForegroundColor Green
    Start-Process $report
} else {
    Write-Host "`nNo report was created; see the output above." -ForegroundColor Red
}
exit $exitCode
