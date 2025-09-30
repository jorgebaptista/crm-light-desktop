# CRMLight Makefile
# Cross-platform build automation (requires PowerShell Core)

.PHONY: help all build test coverage format format-fix security clean ci fast

# Default target
help:
	@echo "CRMLight Build Targets:"
	@echo "  make all         - Build, test, coverage, format check, security scan"
	@echo "  make build       - Build the solution"
	@echo "  make test        - Build and run tests"
	@echo "  make coverage    - Run tests with coverage analysis"
	@echo "  make format      - Check code formatting"
	@echo "  make format-fix  - Fix code formatting issues"
	@echo "  make security    - Run security vulnerability scan"
	@echo "  make clean       - Clean build artifacts"
	@echo "  make ci          - Full CI pipeline"
	@echo "  make fast        - Quick build and test (skip coverage/security)"
	@echo ""
	@echo "Examples:"
	@echo "  make build"
	@echo "  make test"
	@echo "  make all"

all:
	pwsh -File build.ps1 -Target All

build:
	pwsh -File build.ps1 -Target Build

test:
	pwsh -File build.ps1 -Target Test

coverage:
	pwsh -File build.ps1 -Target Coverage

format:
	pwsh -File build.ps1 -Target Format

format-fix:
	pwsh -File build.ps1 -Target FormatFix

security:
	pwsh -File build.ps1 -Target Security

clean:
	pwsh -File build.ps1 -Target Clean

ci:
	pwsh -File build.ps1 -Target CI

fast:
	pwsh -File build.ps1 -Target All -Fast

# Release builds
build-release:
	pwsh -File build.ps1 -Target Build -Configuration Release

test-release:
	pwsh -File build.ps1 -Target Test -Configuration Release
