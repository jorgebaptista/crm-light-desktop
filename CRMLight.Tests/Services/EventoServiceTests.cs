using System;
using System.Linq;
using System.Threading.Tasks;
using CRMLight.Core.Data;
using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using CRMLight.Core.Services;
using CRMLight.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CRMLight.Tests.Services;

public class EventoServiceTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly Microsoft.Data.Sqlite.SqliteConnection _conn;

    public EventoServiceTests()
    {
        (_db, _conn) = TestDbContextFactory.CreateInMemorySqliteDb();
    }

    [Fact]
    public async Task AddPersonParticipantAsync_ReactivatesVoidedParticipant()
    {
        // Arrange
        var repoEvento = new GenericRepository<Evento>(_db);
        var txService = new TransactionService(_db, NullLogger<TransactionService>.Instance);
        var receiptRepo = new GenericRepository<Receipt>(_db);
        var receiptService = new ReceiptService(_db, receiptRepo, txService, NullLogger<ReceiptService>.Instance);
        var svc = new EventoService(repoEvento, _db, txService, receiptService, NullLogger<EventoService>.Instance);

        var ev = await repoEvento.CreateAsync(new Evento { NomeEvento = "Teste", TipoEvento = "Corrida", DataEvento = DateTime.Today });
        var person = new Person { NomeCompleto = "João", Status = PersonStatus.Socio };
        _db.Persons.Add(person);
        await _db.SaveChangesAsync();

        // pre-create a voided participant
        var existing = new EventoPerson { EventoId = ev.ID, PersonId = person.ID, IsVoided = true, VoidedReason = "Teste" };
        _db.EventoPersons.Add(existing);
        await _db.SaveChangesAsync();

        // Act
        var result = await svc.AddPersonParticipantAsync(ev.ID, person.ID, receipt: null);

        // Assert
        Assert.False(result.IsVoided);
        Assert.Equal(existing.Id, result.Id);
        // unique pair should still be unique
        var count = await _db.EventoPersons.CountAsync(ep => ep.EventoId == ev.ID && ep.PersonId == person.ID);
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task GetEventTransactionsAsync_Notes_IncludeVoidedReasons()
    {
        // Arrange baseline services
        var repoEvento = new GenericRepository<Evento>(_db);
        var txService = new TransactionService(_db, NullLogger<TransactionService>.Instance);
        var receiptRepo = new GenericRepository<Receipt>(_db);
        var receiptService = new ReceiptService(_db, receiptRepo, txService, NullLogger<ReceiptService>.Instance);
        var svc = new EventoService(repoEvento, _db, txService, receiptService, NullLogger<EventoService>.Instance);

        var ev = await repoEvento.CreateAsync(new Evento { NomeEvento = "Evento", TipoEvento = "Corrida", DataEvento = DateTime.Today });
        var p = new Person { NomeCompleto = "Ana", Status = PersonStatus.Cliente };
        _db.Persons.Add(p);
        await _db.SaveChangesAsync();

        // Participant (voided)
        var txPart = new Transaction { TransactionDate = DateTime.Today, Type = TransactionType.EventIncome, Description = "Registo", IncomeCents = 1000, EventoId = ev.ID, PersonId = p.ID };
        _db.Transactions.Add(txPart);
        await _db.SaveChangesAsync();
        var ep = new EventoPerson { EventoId = ev.ID, PersonId = p.ID, TransactionId = txPart.ID, IsVoided = true, VoidedReason = "Desistiu" };
        _db.EventoPersons.Add(ep);

        // Lancamento income (voided with details)
        var lanc = new EventoLancamento { EventoId = ev.ID, Nome = "Patrocínio", Detalhes = "Empresa X", Receita = 2000, Despesa = 0, DataLancamento = DateTime.Today, IsVoided = true, VoidedReason = "Erro" };
        _db.EventoLancamentos.Add(lanc);
        await _db.SaveChangesAsync();
        var txIncome = new Transaction { TransactionDate = lanc.DataLancamento, Type = TransactionType.EventIncome, Description = lanc.Nome, IncomeCents = lanc.Receita, EventoLancamentoId = lanc.ID, EventoId = ev.ID };
        _db.Transactions.Add(txIncome);
        await _db.SaveChangesAsync();

        // Act
        var list = await svc.GetEventTransactionsAsync(ev.ID);

        // Assert participant notes
        var partRow = list.FirstOrDefault(t => t.Type == "Participant");
        Assert.NotNull(partRow);
        Assert.Equal("Desistiu", partRow!.Notes);

        // Assert income notes include both details and reason
        var incomeRow = list.FirstOrDefault(t => t.Type == "Income");
        Assert.NotNull(incomeRow);
        Assert.Contains("Empresa X", incomeRow!.Notes);
        Assert.Contains("Erro", incomeRow.Notes);
    }

    public void Dispose()
    {
        _db.Dispose();
        _conn.Dispose();
    }
}

