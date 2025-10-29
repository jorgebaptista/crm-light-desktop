using CRMLight.Core.Data;
using CRMLight.Core.Models;
using CRMLight.Core.Services;
using CRMLight.Services.Pdf;
using CRMLight.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Xunit;

namespace CRMLight.Tests.Integration;

/// <summary>
/// Tests for creating a new Socio with initial quota setup and receipt generation.
/// Verifies that quota fields (TipoQuota, DataAdesao, DataVencimentoQuotas, ValorQuotas) are properly populated.
/// </summary>
public class NewSocioQuotaFieldsTests : IDisposable
{
    private readonly AppDbContext _dbContext;
    private readonly Microsoft.Data.Sqlite.SqliteConnection _connection;
    private readonly PersonService _personService;
    private readonly ReceiptService _receiptService;
    private readonly TransactionService _transactionService;
    private readonly ILogger<PersonService> _personLogger;
    private readonly ILogger<ReceiptService> _receiptLogger;
    private readonly ILogger<TransactionService> _transactionLogger;

    public NewSocioQuotaFieldsTests()
    {
        (_dbContext, _connection) = TestDbContextFactory.CreateInMemorySqliteDb();
        
        _personLogger = new LoggerFactory().CreateLogger<PersonService>();
        _receiptLogger = new LoggerFactory().CreateLogger<ReceiptService>();
        _transactionLogger = new LoggerFactory().CreateLogger<TransactionService>();
        
        var personRepo = new Core.Repositories.GenericRepository<Person>(_dbContext);
        var receiptRepo = new Core.Repositories.GenericRepository<Receipt>(_dbContext);
        
        _personService = new PersonService(personRepo, _dbContext, _personLogger);
        _transactionService = new TransactionService(_dbContext, _transactionLogger);
        _receiptService = new ReceiptService(_dbContext, receiptRepo, _transactionService, _receiptLogger);
    }

    public void Dispose()
    {
        _dbContext?.Dispose();
        _connection?.Dispose();
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task AddNewSocio_WithReceiptGeneration_ShouldPopulateAllQuotaFields()
    {
        // Arrange: Create a new Person as Cliente (default status)
        // CORRECT WORKFLOW: Add person first without membership, then promote to Socio
        var newPerson = new Person
        {
            NomeCompleto = "João Silva",
            Status = PersonStatus.Cliente, // Start as Cliente, not Socio!
            Email = "joao@example.com",
            Telemovel = "912345678"
        };

        // Act: Add person (simulates what UI does)
        var added = await _personService.AddPersonAsync(newPerson);
        Assert.NotNull(added);

        // User then configures membership (simulates receipt dialog parameters)
        var quotaType = TipoQuota.Anual;
        var amountCents = 5000; // €50
        var startDate = DateTime.Today;
        var reference = $"Quota Anual {DateTime.Today.Year}";

        // CORRECT: Promote to Socio FIRST (this populates quota fields)
        var promotedSocio = await _personService.PromoteToSocioAsync(
            added.ID,
            dataAdesao: startDate,
            tipoQuota: quotaType,
            valorQuotasCustom: amountCents
        );

        // Now generate receipt
        var receipt = new Receipt
        {
            PersonId = promotedSocio.ID,
            AmountCents = amountCents,
            Reference = reference,
            IssueDate = startDate,
            Number = "TEST/2025/001"
        };
        await _receiptService.AddAsync(receipt);

        // Assert: Person should have all quota fields populated
        var final = await _personService.GetPersonByIdAsync(added.ID);
        Assert.NotNull(final);
        Assert.Equal(PersonStatus.Socio, final.Status);
        Assert.Equal(quotaType, final.TipoQuota);
        Assert.Equal(startDate.Date, final.DataAdesao!.Value.Date);
        Assert.Equal(startDate.AddMonths(12).Date, final.DataVencimentoQuotas!.Value.Date);
        Assert.Equal(amountCents, final.ValorQuotas);
    }

    [Fact]
    public async Task AddNewSocio_WithoutPromotion_ShouldHaveEmptyQuotaFields()
    {
        // Arrange & Act: Add person with Status=Socio but without calling PromoteToSocioAsync
        var newSocio = new Person
        {
            NomeCompleto = "Maria Costa",
            Status = PersonStatus.Socio, // Just setting status isn't enough!
            Email = "maria@example.com"
        };
        var added = await _personService.AddPersonAsync(newSocio);

        // Assert: Quota fields should be empty
        Assert.Equal(PersonStatus.Socio, added.Status);
        Assert.Null(added.TipoQuota);
        Assert.Null(added.DataAdesao);
        Assert.Null(added.DataVencimentoQuotas);
        Assert.Null(added.ValorQuotas);
    }

    [Fact]
    public async Task PromoteClienteToSocio_ThenGenerateReceipt_ShouldHaveAllFields()
    {
        // Arrange: Start with a Cliente
        var cliente = new Person
        {
            NomeCompleto = "António Pereira",
            Status = PersonStatus.Cliente,
            Email = "antonio@example.com"
        };
        var added = await _personService.AddPersonAsync(cliente);

        // Act: Promote to Socio (this is the correct workflow)
        var quotaType = TipoQuota.Semestral;
        var amountCents = 3000; // €30
        var startDate = DateTime.Today;

        var promoted = await _personService.PromoteToSocioAsync(
            added.ID,
            dataAdesao: startDate,
            tipoQuota: quotaType,
            valorQuotasCustom: amountCents
        );

        // Generate receipt
        var receipt = new Receipt
        {
            PersonId = promoted.ID,
            AmountCents = amountCents,
            Reference = "Quota Semestral 2025",
            IssueDate = startDate,
            Number = "TEST/2025/002"
        };
        await _receiptService.AddAsync(receipt);

        // Assert: All quota fields populated
        Assert.Equal(PersonStatus.Socio, promoted.Status);
        Assert.Equal(quotaType, promoted.TipoQuota);
        Assert.Equal(startDate.Date, promoted.DataAdesao!.Value.Date);
        Assert.Equal(startDate.AddMonths(6).Date, promoted.DataVencimentoQuotas!.Value.Date);
        Assert.Equal(amountCents, promoted.ValorQuotas);
    }

    [Theory]
    [InlineData(TipoQuota.Semestral, 6)]
    [InlineData(TipoQuota.Anual, 12)]
    [InlineData(TipoQuota.Bianual, 24)]
    public async Task PromoteToSocio_DifferentQuotaTypes_ShouldCalculateCorrectDueDate(TipoQuota quotaType, int expectedMonths)
    {
        // Arrange
        var person = new Person
        {
            NomeCompleto = $"Test Person {quotaType}",
            Status = PersonStatus.Cliente,
            Email = $"test.{quotaType}@example.com"
        };
        var added = await _personService.AddPersonAsync(person);

        // Act: Promote with specific quota type
        var startDate = new DateTime(2025, 1, 15);
        var promoted = await _personService.PromoteToSocioAsync(
            added.ID,
            dataAdesao: startDate,
            tipoQuota: quotaType
        );

        // Assert: Due date calculated correctly
        var expectedDueDate = startDate.AddMonths(expectedMonths);
        Assert.Equal(expectedDueDate.Date, promoted.DataVencimentoQuotas!.Value.Date);
        Assert.Equal(quotaType, promoted.TipoQuota);
    }
}
