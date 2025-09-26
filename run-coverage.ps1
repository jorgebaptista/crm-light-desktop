#!/usr/bin/env pwsh
# CRMLight Code Coverage Script
# Runs tests with coverage and generates reports

param(
    [string]$Format = "all",
    [switch]$OpenReport = $false
)

Write-Host "🧪 Running CRMLight code coverage analysis..." -ForegroundColor Cyan

# Clean up previous coverage data
Write-Host "🧹 Cleaning up previous coverage data..." -ForegroundColor Yellow
Remove-Item -Path "coverage*" -Recurse -Force -ErrorAction SilentlyContinue

# Run tests with coverage on main test project
Write-Host "🔬 Running tests with coverage collection..." -ForegroundColor Green
dotnet test CRMLight.Tests/CRMLight.Tests.csproj `
    -p:CollectCoverage=true `
    -p:CoverletOutputFormat=cobertura `
    -p:CoverletOutput=../coverage/

if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ Tests failed!" -ForegroundColor Red
    exit 1
}

# Run UI tests with coverage (collect separately due to merging issues)
Write-Host "🎨 Running UI tests with coverage..." -ForegroundColor Green
dotnet test CRMLight.UI.Tests/CRMLight.UI.Tests.csproj `
    -p:CollectCoverage=true `
    -p:CoverletOutputFormat=cobertura `
    -p:CoverletOutput=../coverage-ui/

# Generate reports based on format parameter
switch ($Format.ToLower()) {
    "html" {
        Write-Host "📊 Generating HTML coverage report..." -ForegroundColor Magenta
        reportgenerator -reports:"coverage/coverage.cobertura.xml;coverage-ui/coverage.cobertura.xml" -targetdir:"coverage-report" -reporttypes:Html
        
        if ($OpenReport) {
            Write-Host "🌐 Opening coverage report in browser..." -ForegroundColor Cyan
            Start-Process "coverage-report/index.html"
        }
    }
    "summary" {
        Write-Host "📋 Generating text summary..." -ForegroundColor Magenta
        reportgenerator -reports:"coverage/coverage.cobertura.xml;coverage-ui/coverage.cobertura.xml" -targetdir:"coverage-report" -reporttypes:TextSummary
        Get-Content "coverage-report/Summary.txt"
    }
    "all" {
        Write-Host "📊 Generating comprehensive coverage reports..." -ForegroundColor Magenta
        
        # HTML Report
        reportgenerator -reports:"coverage/coverage.cobertura.xml;coverage-ui/coverage.cobertura.xml" -targetdir:"coverage-report" -reporttypes:Html
        
        # Text Summary  
        reportgenerator -reports:"coverage/coverage.cobertura.xml;coverage-ui/coverage.cobertura.xml" -targetdir:"coverage-report" -reporttypes:TextSummary
        
        Write-Host "`n📋 Coverage Summary:" -ForegroundColor Yellow
        Write-Host "=" * 50 -ForegroundColor Yellow
        
        # Display key metrics first
        $summaryContent = Get-Content "coverage-report/Summary.txt"
        $summaryLines = $summaryContent | Select-Object -First 25
        
        foreach ($line in $summaryLines) {
            if ($line -like "*Line coverage:*" -or $line -like "*Branch coverage:*" -or $line -like "*Method coverage:*") {
                Write-Host $line -ForegroundColor Green
            } elseif ($line -like "*CRMLight.Core*" -or $line -like "*CRMLight                *") {
                Write-Host $line -ForegroundColor Cyan
            } else {
                Write-Host $line -ForegroundColor White
            }
        }
        
        Write-Host "`n💡 Tip: View the full detailed report in coverage-report/index.html" -ForegroundColor Yellow
        
        if ($OpenReport) {
            Write-Host "🌐 Opening coverage report in browser..." -ForegroundColor Cyan
            Start-Process "coverage-report/index.html"
        }
    }
}

Write-Host "`n✅ Coverage analysis completed!" -ForegroundColor Green
Write-Host "📁 Results available in:" -ForegroundColor Cyan
Write-Host "   - coverage/coverage.cobertura.xml (raw data)" -ForegroundColor Gray
Write-Host "   - coverage-report/index.html (detailed HTML report)" -ForegroundColor Gray
Write-Host "   - coverage-report/Summary.txt (text summary)" -ForegroundColor Gray