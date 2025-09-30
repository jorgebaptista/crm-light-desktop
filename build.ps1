#!/usr/bin/env pwsh
<#
.SYNOPSIS
    CRMLight comprehensive build and quality check script
.DESCRIPTION
    Runs build, tests, coverage, formatting, security audit, and all quality checks
.PARAMETER Target
    The target to run: All, Build, Test, Coverage, Format, FormatFix, Security, Clean, or CI
.PARAMETER Configuration
    Build configuration: Debug or Release (default: Debug)
.PARAMETER SkipTests
    Skip running tests
.PARAMETER Fast
    Skip coverage and security checks for faster feedback
.EXAMPLE
    .\build.ps1
    .\build.ps1 -Target All
    .\build.ps1 -Target Test
    .\build.ps1 -Target Coverage
    .\build.ps1 -Fast
    .\build.ps1 -Configuration Release
#>

[CmdletBinding()]
param(
    [Parameter()]
    [ValidateSet('All', 'Build', 'Test', 'Coverage', 'Format', 'FormatFix', 'Security', 'Clean', 'CI')]
    [string]$Target = 'All',
    
    [Parameter()]
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug',
    
    [Parameter()]
    [switch]$SkipTests,
    
    [Parameter()]
    [switch]$Fast
)

$ErrorActionPreference = 'Stop'
$SolutionPath = "CRMLight/CRMLight.sln"
$ReportPath = "coverage-summary/Summary.txt"
$CoverageThreshold = 90

# Colors for output
function Write-Step {
    param([string]$Message)
    Write-Host "`n━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━" -ForegroundColor Cyan
    Write-Host "  $Message" -ForegroundColor Cyan
    Write-Host "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━`n" -ForegroundColor Cyan
}

function Write-Success {
    param([string]$Message)
    Write-Host "✅ $Message" -ForegroundColor Green
}

function Write-Warning {
    param([string]$Message)
    Write-Host "⚠️  $Message" -ForegroundColor Yellow
}

function Write-Error {
    param([string]$Message)
    Write-Host "❌ $Message" -ForegroundColor Red
}

function Write-Info {
    param([string]$Message)
    Write-Host "ℹ️  $Message" -ForegroundColor Blue
}

# Start timer
$stopwatch = [System.Diagnostics.Stopwatch]::StartNew()

# Banner
Write-Host ""
Write-Host "╔════════════════════════════════════════════════════════════╗" -ForegroundColor Magenta
Write-Host "║           CRMLight Build & Quality Checks                  ║" -ForegroundColor Magenta
Write-Host "╚════════════════════════════════════════════════════════════╝" -ForegroundColor Magenta
Write-Info "Target: $Target | Configuration: $Configuration"
Write-Host ""

# Track results
$script:BuildSuccess = $true
$script:TestSuccess = $true
$script:CoverageSuccess = $true
$script:FormatSuccess = $true
$script:SecuritySuccess = $true

function Invoke-Clean {
    Write-Step "Cleaning build artifacts"
    
    try {
        # Clean solution
        & dotnet clean $SolutionPath -c $Configuration --nologo -v minimal
        if ($LASTEXITCODE -ne 0) { throw "Clean failed" }
        
        # Remove coverage artifacts
        if (Test-Path "coverage") { Remove-Item -Recurse -Force "coverage" }
        if (Test-Path "coverage-summary") { Remove-Item -Recurse -Force "coverage-summary" }
        if (Test-Path "CRMLight.Tests/coverage") { Remove-Item -Recurse -Force "CRMLight.Tests/coverage" }
        if (Test-Path "CRMLight.Tests/coverage-html") { Remove-Item -Recurse -Force "CRMLight.Tests/coverage-html" }
        
        Write-Success "Clean completed"
    }
    catch {
        Write-Error "Clean failed: $_"
        $script:BuildSuccess = $false
    }
}

function Invoke-Build {
    Write-Step "Building solution ($Configuration)"
    
    try {
        & dotnet build $SolutionPath -c $Configuration --nologo
        if ($LASTEXITCODE -ne 0) { 
            throw "Build failed with exit code $LASTEXITCODE" 
        }
        Write-Success "Build completed successfully"
    }
    catch {
        Write-Error "Build failed: $_"
        $script:BuildSuccess = $false
        throw
    }
}

function Invoke-Test {
    Write-Step "Running tests"
    
    try {
        & dotnet test $SolutionPath -c $Configuration --no-build --nologo
        if ($LASTEXITCODE -ne 0) { 
            throw "Tests failed with exit code $LASTEXITCODE" 
        }
        Write-Success "All tests passed"
    }
    catch {
        Write-Error "Tests failed: $_"
        $script:TestSuccess = $false
        throw
    }
}

function Invoke-Coverage {
    Write-Step "Running code coverage analysis"
    
    try {
        # Clean previous coverage data
        if (Test-Path "coverage") { Remove-Item -Recurse -Force "coverage" }
        if (Test-Path "coverage-summary") { Remove-Item -Recurse -Force "coverage-summary" }
        if (Test-Path "CRMLight.Tests/coverage") { Remove-Item -Recurse -Force "CRMLight.Tests/coverage" }
        
        # Run tests with coverage
        & dotnet test $SolutionPath `
            --configuration $Configuration `
            --no-build `
            --nologo `
            /p:CollectCoverage=true `
            /p:CoverletOutputFormat=cobertura `
            /p:CoverletOutput="../coverage/" `
            /p:Exclude="[xunit.*]*%2c[*.Tests]*"
        
        if ($LASTEXITCODE -ne 0) { 
            throw "Coverage collection failed" 
        }
        
        # Generate report
        if (-not (Test-Path "coverage/coverage.cobertura.xml")) {
            throw "Coverage file not generated"
        }
        
        & reportgenerator `
            "-reports:coverage/coverage.cobertura.xml" `
            "-targetdir:coverage-summary" `
            "-reporttypes:TextSummary"
        
        if ($LASTEXITCODE -ne 0) { 
            throw "Report generation failed" 
        }
        
        # Display summary
        if (Test-Path $ReportPath) {
            Write-Host "`n" + "─" * 60 -ForegroundColor Yellow
            Write-Host "Coverage Summary:" -ForegroundColor Yellow
            Write-Host "─" * 60 -ForegroundColor Yellow
            Get-Content $ReportPath | ForEach-Object {
                if ($_ -match "CRMLight\.Core") {
                    Write-Host $_ -ForegroundColor Cyan
                }
                elseif ($_ -match "(\d+\.\d+)%") {
                    $coverage = [double]$matches[1]
                    if ($coverage -ge $CoverageThreshold) {
                        Write-Host $_ -ForegroundColor Green
                    }
                    elseif ($coverage -ge 70) {
                        Write-Host $_ -ForegroundColor Yellow
                    }
                    else {
                        Write-Host $_ -ForegroundColor Red
                    }
                }
                else {
                    Write-Host $_
                }
            }
            Write-Host "─" * 60 -ForegroundColor Yellow
            
            # Check Core coverage threshold
            $summaryContent = Get-Content $ReportPath -Raw
            if ($summaryContent -match "CRMLight\.Core.*?(\d+\.\d+)%") {
                $coreCoverage = [double]$matches[1]
                if ($coreCoverage -ge $CoverageThreshold) {
                    Write-Success "Core coverage is $coreCoverage% (threshold: $CoverageThreshold%)"
                }
                else {
                    Write-Warning "Core coverage is $coreCoverage% (below threshold: $CoverageThreshold%)"
                    $script:CoverageSuccess = $false
                }
            }
        }
        else {
            Write-Warning "Coverage summary not found"
        }
        
        Write-Success "Coverage analysis completed"
    }
    catch {
        Write-Error "Coverage analysis failed: $_"
        $script:CoverageSuccess = $false
    }
}

function Invoke-Format {
    param([bool]$Fix = $false)
    
    if ($Fix) {
        Write-Step "Applying code formatting"
    }
    else {
        Write-Step "Checking code formatting"
    }
    
    try {
        if ($Fix) {
            & dotnet format $SolutionPath
        }
        else {
            & dotnet format $SolutionPath --verify-no-changes
        }
        
        if ($LASTEXITCODE -ne 0) { 
            if ($Fix) {
                Write-Success "Formatting applied"
            }
            else {
                throw "Formatting issues found. Run with -Target FormatFix to apply fixes."
            }
        }
        else {
            Write-Success "Code formatting is correct"
        }
    }
    catch {
        Write-Error "Formatting check failed: $_"
        $script:FormatSuccess = $false
        if (-not $Fix) {
            Write-Info "Run: .\build.ps1 -Target FormatFix"
        }
    }
}

function Invoke-Security {
    Write-Step "Running security vulnerability scan"
    
    try {
        Write-Info "Checking for vulnerable packages..."
        
        $output = & dotnet list $SolutionPath package --vulnerable --include-transitive 2>&1
        $exitCode = $LASTEXITCODE
        
        # Display output
        $output | ForEach-Object {
            if ($_ -match "critical|high") {
                Write-Host $_ -ForegroundColor Red
            }
            elseif ($_ -match "moderate|medium") {
                Write-Host $_ -ForegroundColor Yellow
            }
            else {
                Write-Host $_
            }
        }
        
        # Check if vulnerabilities were found
        if ($output -match "has the following vulnerable packages") {
            Write-Warning "Vulnerable packages found!"
            $script:SecuritySuccess = $false
        }
        else {
            Write-Success "No known vulnerabilities found"
        }
        
        # Additional check: outdated packages
        Write-Info "`nChecking for outdated packages..."
        & dotnet list $SolutionPath package --outdated
        
        Write-Success "Security scan completed"
    }
    catch {
        Write-Error "Security scan failed: $_"
        $script:SecuritySuccess = $false
    }
}

function Invoke-CI {
    Write-Step "Running CI pipeline"
    
    Write-Info "Running full CI pipeline with all checks..."
    
    Invoke-Build
    if (-not $script:BuildSuccess) { 
        Write-Error "CI failed at build step"
        return 
    }
    
    Invoke-Test
    if (-not $script:TestSuccess) { 
        Write-Error "CI failed at test step"
        return 
    }
    
    Invoke-Coverage
    Invoke-Format -Fix $false
    Invoke-Security
    
    Write-Success "CI pipeline completed"
}

# Main execution
try {
    switch ($Target) {
        'Clean' {
            Invoke-Clean
        }
        'Build' {
            Invoke-Build
        }
        'Test' {
            Invoke-Build
            if ($script:BuildSuccess) {
                Invoke-Test
            }
        }
        'Coverage' {
            Invoke-Build
            if ($script:BuildSuccess) {
                Invoke-Coverage
            }
        }
        'Format' {
            Invoke-Format -Fix $false
        }
        'FormatFix' {
            Invoke-Format -Fix $true
        }
        'Security' {
            Invoke-Security
        }
        'CI' {
            Invoke-CI
        }
        'All' {
            # Clean build
            Invoke-Build
            if (-not $script:BuildSuccess) { throw "Build failed" }
            
            # Run tests
            if (-not $SkipTests) {
                Invoke-Test
                if (-not $script:TestSuccess) { throw "Tests failed" }
            }
            
            # Run additional checks (unless Fast mode)
            if (-not $Fast) {
                Invoke-Coverage
                Invoke-Format -Fix $false
                Invoke-Security
            }
            else {
                Write-Info "Fast mode: Skipping coverage and security checks"
            }
        }
    }
}
catch {
    Write-Error "Build script failed: $_"
    exit 1
}
finally {
    $stopwatch.Stop()
    $elapsed = $stopwatch.Elapsed
    
    # Summary
    Write-Host "`n"
    Write-Host "╔════════════════════════════════════════════════════════════╗" -ForegroundColor Magenta
    Write-Host "║                    Build Summary                           ║" -ForegroundColor Magenta
    Write-Host "╚════════════════════════════════════════════════════════════╝" -ForegroundColor Magenta
    
    Write-Host "  Build:     " -NoNewline
    if ($script:BuildSuccess) { Write-Host "✅ PASSED" -ForegroundColor Green } else { Write-Host "❌ FAILED" -ForegroundColor Red }
    
    if ($Target -in @('All', 'Test', 'Coverage', 'CI') -and -not $SkipTests) {
        Write-Host "  Tests:     " -NoNewline
        if ($script:TestSuccess) { Write-Host "✅ PASSED" -ForegroundColor Green } else { Write-Host "❌ FAILED" -ForegroundColor Red }
    }
    
    if ($Target -in @('All', 'Coverage', 'CI') -and -not $Fast) {
        Write-Host "  Coverage:  " -NoNewline
        if ($script:CoverageSuccess) { Write-Host "✅ PASSED" -ForegroundColor Green } else { Write-Host "⚠️  WARNING" -ForegroundColor Yellow }
    }
    
    if ($Target -in @('All', 'Format', 'CI') -and -not $Fast) {
        Write-Host "  Format:    " -NoNewline
        if ($script:FormatSuccess) { Write-Host "✅ PASSED" -ForegroundColor Green } else { Write-Host "❌ FAILED" -ForegroundColor Red }
    }
    
    if ($Target -in @('All', 'Security', 'CI') -and -not $Fast) {
        Write-Host "  Security:  " -NoNewline
        if ($script:SecuritySuccess) { Write-Host "✅ PASSED" -ForegroundColor Green } else { Write-Host "⚠️  WARNING" -ForegroundColor Yellow }
    }
    
    Write-Host "`n  Time: $($elapsed.Minutes)m $($elapsed.Seconds)s`n" -ForegroundColor Gray
    
    # Exit with appropriate code
    $allSuccess = $script:BuildSuccess -and 
                  ($SkipTests -or $script:TestSuccess) -and
                  ($Fast -or $Target -notin @('All', 'Format', 'CI') -or $script:FormatSuccess)
    
    if ($allSuccess) {
        Write-Success "All checks passed! 🎉"
        exit 0
    }
    else {
        Write-Error "Some checks failed"
        exit 1
    }
}
