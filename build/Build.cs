using Nuke.Common;
using Nuke.Common.CI.GitHubActions;
using Nuke.Common.IO;
using Nuke.Common.ProjectModel;
using Nuke.Common.Tooling;
using Nuke.Common.Tools.DotNet;
using Nuke.Common.Utilities.Collections;
using System;
using System.Linq;
using System.Text.RegularExpressions;
using static Nuke.Common.Tools.DotNet.DotNetTasks;

[GitHubActions(
    "ci",
    GitHubActionsImage.WindowsLatest,
    OnPushBranches = new[] { "main" },
    OnPullRequestBranches = new[] { "main" },
    InvokedTargets = new[] { nameof(CI) },
    EnableGitHubToken = true,
    AutoGenerate = false)]  // Disabled: Using existing main.yml workflow
internal partial class Build : NukeBuild
{
    /// <summary>
    /// CRMLight Build System
    /// Supports: Build, Test, Coverage, Format, Security checks
    /// Usage: nuke [target] [--configuration Debug|Release]
    /// Examples:
    ///   nuke                    - Default: Build solution
    ///   nuke Test               - Build and run tests
    ///   nuke Coverage           - Build, test with coverage
    ///   nuke Format             - Check code formatting
    ///   nuke FormatFix          - Fix code formatting
    ///   nuke Security           - Check for vulnerabilities
    ///   nuke Fast               - Quick build + test
    ///   nuke CI                 - Full CI pipeline
    /// </summary>
    public static int Main() => Execute<Build>(x => x.Compile);

    [Parameter("Configuration to build - Default is 'Debug' (local) or 'Release' (server)")]
    private readonly Configuration Configuration = IsLocalBuild ? Configuration.Debug : Configuration.Release;

    [Parameter("Skip running tests")]
    private readonly bool SkipTests;

    [Parameter("Coverage threshold percentage (default: 90)")]
    private readonly int CoverageThreshold = 90;

    [Solution] private readonly Solution Solution;

    [GeneratedRegex(@"(\d+\.?\d*)%")]
    private static partial Regex PercentageRegex();

    private AbsolutePath SourceDirectory => RootDirectory / "CRMLight";
    private AbsolutePath TestsDirectory => RootDirectory / "CRMLight.Tests";
    private AbsolutePath UITestsDirectory => RootDirectory / "CRMLight.UI.Tests";
    private AbsolutePath CoverageDirectory => RootDirectory / "coverage";
    private AbsolutePath CoverageSummaryDirectory => RootDirectory / "coverage-summary";
    private AbsolutePath TestResultsDirectory => RootDirectory / "TestResults";

    private Target Banner => _ => _
        .Before(Clean)
        .Executes(() =>
        {
            Serilog.Log.Information("╔════════════════════════════════════════════════════════════╗");
            Serilog.Log.Information("║           CRMLight Build System (NUKE)                     ║");
            Serilog.Log.Information("╚════════════════════════════════════════════════════════════╝");
            Serilog.Log.Information("Configuration: {Configuration}", Configuration);
        });

    private Target Clean => _ => _
        .Before(Restore)
        .Executes(() =>
        {
            Serilog.Log.Information("🧹 Cleaning build artifacts...");
            SourceDirectory.GlobDirectories("**/bin", "**/obj").ForEach(x => x.DeleteDirectory());
            TestsDirectory.GlobDirectories("**/bin", "**/obj").ForEach(x => x.DeleteDirectory());
            UITestsDirectory.GlobDirectories("**/bin", "**/obj").ForEach(x => x.DeleteDirectory());
            CoverageDirectory.DeleteDirectory();
            CoverageSummaryDirectory.DeleteDirectory();
            TestResultsDirectory.DeleteDirectory();
            Serilog.Log.Information("✅ Clean completed");
        });

    private Target Restore => _ => _
        .DependsOn(Banner)
        .Executes(() =>
        {
            Serilog.Log.Information("📦 Restoring packages...");

            // In Release mode, restore MAUI project with runtime first
            // This ensures the runtime pack is downloaded for MAUI
            if (Configuration == Configuration.Release)
            {
                Serilog.Log.Information("📦 Restoring MAUI project with win-x64 runtime for Release build...");
                DotNetRestore(s => s
                    .SetProjectFile(SourceDirectory / "CRMLight.csproj")
                    .SetRuntime("win-x64"));
            }

            // Restore entire solution (this will use existing packages)
            DotNetRestore(s => s
                .SetProjectFile(Solution));

            Serilog.Log.Information("✅ Restore completed");
        });

    private Target Compile => _ => _
        .DependsOn(Restore)
        .Executes(() =>
        {
            Serilog.Log.Information("🔨 Building solution ({Configuration})...", Configuration);
            DotNetBuild(s => s
                .SetProjectFile(Solution)
                .SetConfiguration(Configuration)
                .EnableNoRestore());
            Serilog.Log.Information("✅ Build completed successfully");
        });

    private Target Test => _ => _
        .DependsOn(Compile)
        .Executes(() =>
        {
            if (SkipTests)
            {
                Serilog.Log.Information("⏭️  Tests skipped");
                return;
            }

            Serilog.Log.Information("🧪 Running tests...");
            DotNetTest(s => s
                .SetProjectFile(Solution)
                .SetConfiguration(Configuration)
                .EnableNoBuild()
                .EnableNoRestore());
            Serilog.Log.Information("✅ All tests passed");
        });

    private Target Coverage => _ => _
        .DependsOn(Compile)
        .Executes(() =>
        {
            Serilog.Log.Information("📊 Running code coverage analysis...");

            // Clean previous coverage
            CoverageDirectory.DeleteDirectory();
            CoverageSummaryDirectory.DeleteDirectory();

            // Run tests with coverage for main test project
            DotNetTest(s => s
                .SetProjectFile(TestsDirectory / "CRMLight.Tests.csproj")
                .SetConfiguration(Configuration)
                .EnableNoBuild()
                .EnableNoRestore()
                .SetDataCollector("XPlat Code Coverage")
                .SetResultsDirectory(CoverageDirectory));

            // Run tests with coverage for UI test project
            DotNetTest(s => s
                .SetProjectFile(UITestsDirectory / "CRMLight.UI.Tests.csproj")
                .SetConfiguration(Configuration)
                .EnableNoBuild()
                .EnableNoRestore()
                .SetDataCollector("XPlat Code Coverage")
                .SetResultsDirectory(CoverageDirectory / "ui"));

            // Find the coverage file
            var coverageFile = CoverageDirectory.GlobFiles("**/coverage.cobertura.xml").FirstOrDefault();
            if (coverageFile == null)
            {
                Serilog.Log.Warning("⚠️  Coverage file not found");
                return;
            }

            // Generate report
            Serilog.Log.Information("📈 Generating coverage report...");
            ProcessTasks.StartProcess("reportgenerator",
                $"-reports:{coverageFile} " +
                $"-targetdir:{CoverageSummaryDirectory} " +
                $"-reporttypes:TextSummary;Html")
                .AssertZeroExitCode();

            // Display summary
            var summaryFile = CoverageSummaryDirectory / "Summary.txt";
            if (summaryFile.FileExists())
            {
                Serilog.Log.Information("────────────────────────────────────────────────────────────");
                Serilog.Log.Information("Coverage Summary:");
                Serilog.Log.Information("────────────────────────────────────────────────────────────");
                var summary = summaryFile.ReadAllText();
                foreach (var line in summary.Split('\n'))
                {
                    if (line.Contains("CRMLight.Core"))
                        Serilog.Log.Information(line);
                }
                Serilog.Log.Information("────────────────────────────────────────────────────────────");

                // Check Core coverage threshold
                var coreLine = summary.Split('\n').FirstOrDefault(l => l.Contains("CRMLight.Core", StringComparison.Ordinal));
                if (coreLine != null && coreLine.Contains('%'))
                {
                    var percentMatch = PercentageRegex().Match(coreLine);
                    if (percentMatch.Success && double.TryParse(percentMatch.Groups[1].Value, out var coverage))
                    {
                        if (coverage >= CoverageThreshold)
                            Serilog.Log.Information("✅ Core coverage is {Coverage}% (threshold: {Threshold}%)", coverage, CoverageThreshold);
                        else
                            Serilog.Log.Warning("⚠️  Core coverage is {Coverage}% (below threshold: {Threshold}%)", coverage, CoverageThreshold);
                    }
                }
            }

            Serilog.Log.Information("✅ Coverage analysis completed");
        });

    private Target Format => _ => _
        .Executes(() =>
        {
            Serilog.Log.Information("🎨 Checking code formatting...");
            DotNet($"format {Solution} --verify-no-changes");
            Serilog.Log.Information("✅ Code formatting is correct");
        });

    private Target FormatFix => _ => _
        .Executes(() =>
        {
            Serilog.Log.Information("🎨 Applying code formatting...");
            DotNet($"format {Solution}");
            Serilog.Log.Information("✅ Formatting applied");
        });

    private Target Security => _ => _
        .DependsOn(Restore)
        .Executes(() =>
        {
            Serilog.Log.Information("🔒 Running security vulnerability scan...");
            DotNet($"list {Solution} package --vulnerable --include-transitive");

            Serilog.Log.Information("");
            Serilog.Log.Information("📦 Checking for outdated packages...");
            DotNet($"list {Solution} package --outdated");

            Serilog.Log.Information("✅ Security scan completed");
        });

    private Target Fast => _ => _
        .DependsOn(Compile, Test)
        .Executes(() =>
        {
            Serilog.Log.Information("✅ Fast build completed!");
        });

    private Target CI => _ => _
        .DependsOn(Compile, Test, Coverage, Format, Security)
        .Executes(() =>
        {
            Serilog.Log.Information("✅ CI pipeline completed successfully!");
        });

    private Target Full => _ => _
        .DependsOn(Compile, Test, Coverage, Format, Security)
        .Executes(() =>
        {
            Serilog.Log.Information("✅ Full validation completed!");
        });
}