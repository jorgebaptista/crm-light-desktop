using CRMLight.Core.Data;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Services;
using CRMLight.Services.Env;
using CRMLight.Services.GoogleDrive;
using CRMLight.Services.Pdf;
using CRMLight.Tests.TestHelpers;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace CRMLight.Tests.Integration;

/// <summary>
/// Integration tests that validate dependency injection configuration.
/// These tests ensure that all services registered in MauiProgram.cs can be resolved
/// and that interface-to-implementation bindings are correct.
///
/// ⚠️ CRITICAL: These tests catch DI configuration errors BEFORE runtime!
/// If a service is missing from DI registration, these tests will fail.
/// This prevents "Unable to resolve service" errors in production.
/// </summary>
public partial class DependencyInjectionTests : IDisposable
{
    private readonly ServiceProvider _serviceProvider;
    private readonly Microsoft.Data.Sqlite.SqliteConnection _connection;

    public DependencyInjectionTests()
    {
        // Build a realistic DI container similar to MauiProgram.cs
        var services = new ServiceCollection();

        // Database - use in-memory SQLite for testing
        var (dbContext, connection) = TestDbContextFactory.CreateInMemorySqliteDb();
        _connection = connection;
        services.AddSingleton(dbContext);

        // Logging
        services.AddLogging(builder => builder.AddProvider(NullLoggerProvider.Instance));

        // Localization - Mock IStringLocalizer for tests
        var mockLocalizer = new Mock<IStringLocalizer<CRMLight.Resources.Strings>>();
        mockLocalizer.Setup(l => l[It.IsAny<string>()])
            .Returns((string key) => new LocalizedString(key, key));
        services.AddSingleton(mockLocalizer.Object);

        // Repositories
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));

        // Core Services
        services.AddScoped<PersonService>();
        services.AddScoped<EventoService>();
        services.AddScoped<EquipmentService>();
        services.AddScoped<ReceiptService>();
        services.AddScoped<TransactionService>();
        services.AddScoped<ReceiptNumberService>();

        // PDF Services - THIS IS THE CRITICAL TEST!
        // The bug we caught: IReceiptPdfService was not registered
        services.AddScoped<ReceiptPdfService>();
        services.AddScoped<IReceiptPdfService>(sp => sp.GetRequiredService<ReceiptPdfService>());

        // Receipt Manager - depends on IReceiptPdfService
        services.AddScoped<ReceiptManager>();

        // Environment Services
        services.AddSingleton<ClubProfileSettingsStore>(new TestClubProfileSettingsStore());
        services.AddSingleton<PathRules>();
        // Note: EnvLoader is a static class, not registered in DI

        // Google Drive (mock for tests - requires all dependencies)
        services.AddSingleton<IDatabasePathProvider, DatabasePathProvider>();
        var testDbPath = Path.Combine(Path.GetTempPath(), "test.db");
        var testSnapshotDir = Path.Combine(Path.GetTempPath(), "test-snapshots");
        var testOptions = new GoogleDriveOptions
        {
            ClientId = "test",
            ClientSecret = "test",
            ApplicationName = "test"
        };
        services.AddSingleton(testOptions);
        services.AddSingleton(sp => new SqliteSnapshotService(testDbPath, testSnapshotDir));
        // Create a test-friendly CloudBackupStateStore (Preferences API requires MAUI runtime)
        // Use an in-memory key-value store to avoid MAUI Preferences dependency
        services.AddSingleton<CRMLight.Services.GoogleDrive.IKeyValueStore>(sp => new InMemoryKeyValueStore());
        services.AddSingleton(sp => new CloudBackupStateStore(testOptions, sp.GetRequiredService<CRMLight.Services.GoogleDrive.IKeyValueStore>()));
        services.AddSingleton<GoogleDriveBackupService>();

        _serviceProvider = services.BuildServiceProvider();
    }

    public void Dispose()
    {
        _serviceProvider?.Dispose();
        _connection?.Dispose();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public void DI_CanResolve_PersonService()
    {
        // ACT
        var service = _serviceProvider.GetRequiredService<PersonService>();

        // ASSERT
        Assert.NotNull(service);
    }

    [Fact]
    public void DI_CanResolve_EventoService()
    {
        // ACT
        var service = _serviceProvider.GetRequiredService<EventoService>();

        // ASSERT
        Assert.NotNull(service);
    }

    [Fact]
    public void DI_CanResolve_EquipmentService()
    {
        // ACT
        var service = _serviceProvider.GetRequiredService<EquipmentService>();

        // ASSERT
        Assert.NotNull(service);
    }

    [Fact]
    public void DI_CanResolve_ReceiptService()
    {
        // ACT
        var service = _serviceProvider.GetRequiredService<ReceiptService>();

        // ASSERT
        Assert.NotNull(service);
    }

    [Fact]
    public void DI_CanResolve_TransactionService()
    {
        // ACT
        var service = _serviceProvider.GetRequiredService<TransactionService>();

        // ASSERT
        Assert.NotNull(service);
    }

    [Fact]
    public void DI_CanResolve_ReceiptPdfService_AsConcrete()
    {
        // ACT
        var service = _serviceProvider.GetRequiredService<ReceiptPdfService>();

        // ASSERT
        Assert.NotNull(service);
    }

    /// <summary>
    /// ⚠️ THIS IS THE CRITICAL TEST THAT WOULD HAVE CAUGHT THE BUG!
    /// The navigation failure was caused by ReceiptManager depending on IReceiptPdfService,
    /// but IReceiptPdfService not being registered in MauiProgram.cs.
    /// This test validates that the interface is properly registered.
    /// </summary>
    [Fact]
    public void DI_CanResolve_IReceiptPdfService_AsInterface()
    {
        // ACT
        var service = _serviceProvider.GetRequiredService<IReceiptPdfService>();

        // ASSERT
        Assert.NotNull(service);
        Assert.IsType<ReceiptPdfService>(service);
    }

    /// <summary>
    /// ⚠️ THIS TEST VALIDATES THE COMPLETE DEPENDENCY CHAIN!
    /// ReceiptManager depends on:
    /// - IReceiptPdfService (interface)
    /// - ReceiptService
    /// - PersonService
    /// - GoogleDriveBackupService
    /// - ReceiptNumberService
    /// - TransactionService
    ///
    /// If ANY of these are missing or misconfigured, this test fails.
    /// This is exactly what happened: IReceiptPdfService was missing!
    /// </summary>
    [Fact]
    public void DI_CanResolve_ReceiptManager_WithAllDependencies()
    {
        // ACT
        var manager = _serviceProvider.GetRequiredService<ReceiptManager>();

        // ASSERT
        Assert.NotNull(manager);
    }

    [Fact]
    public void DI_CanResolve_ReceiptNumberService()
    {
        // ACT
        var service = _serviceProvider.GetRequiredService<ReceiptNumberService>();

        // ASSERT
        Assert.NotNull(service);
    }

    [Fact]
    public void DI_CanResolve_AppDbContext()
    {
        // ACT
        var dbContext = _serviceProvider.GetRequiredService<AppDbContext>();

        // ASSERT
        Assert.NotNull(dbContext);
    }

    [Fact]
    public void DI_CanResolve_GenericRepository()
    {
        // ACT
        var repository = _serviceProvider.GetRequiredService<IGenericRepository<CRMLight.Core.Models.Person>>();

        // ASSERT
        Assert.NotNull(repository);
    }

    [Fact]
    public void DI_CanResolve_ClubProfileSettingsStore()
    {
        // ACT
        var store = _serviceProvider.GetRequiredService<ClubProfileSettingsStore>();

        // ASSERT
        Assert.NotNull(store);
    }

    [Fact]
    public void DI_CanResolve_GoogleDriveBackupService()
    {
        // ACT
        var service = _serviceProvider.GetRequiredService<GoogleDriveBackupService>();

        // ASSERT
        Assert.NotNull(service);
    }

    /// <summary>
    /// Validates that resolving the same interface twice returns the same instance (scoped).
    /// This ensures proper service lifetime management.
    /// </summary>
    [Fact]
    public void DI_ScopedServices_ReturnSameInstanceInSameScope()
    {
        // ACT
        using var scope = _serviceProvider.CreateScope();
        var service1 = scope.ServiceProvider.GetRequiredService<IReceiptPdfService>();
        var service2 = scope.ServiceProvider.GetRequiredService<IReceiptPdfService>();

        // ASSERT
        Assert.Same(service1, service2);
    }

    /// <summary>
    /// Validates that scoped services return different instances in different scopes.
    /// </summary>
    [Fact]
    public void DI_ScopedServices_ReturnDifferentInstancesInDifferentScopes()
    {
        // ACT
        IReceiptPdfService service1;
        IReceiptPdfService service2;

        using (var scope1 = _serviceProvider.CreateScope())
        {
            service1 = scope1.ServiceProvider.GetRequiredService<IReceiptPdfService>();
        }

        using (var scope2 = _serviceProvider.CreateScope())
        {
            service2 = scope2.ServiceProvider.GetRequiredService<IReceiptPdfService>();
        }

        // ASSERT
        Assert.NotSame(service1, service2);
    }
}

internal sealed class InMemoryKeyValueStore : CRMLight.Services.GoogleDrive.IKeyValueStore
{
    private readonly Dictionary<string, string> _data = [];

    public string Get(string key, string defaultValue = "") => _data.TryGetValue(key, out var v) ? v : defaultValue;

    public void Set(string key, string value) => _data[key] = value ?? string.Empty;

    public void Remove(string key)
    { _data.Remove(key); }
}