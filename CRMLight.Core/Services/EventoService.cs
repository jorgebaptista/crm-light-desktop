using CRMLight.Core.Data;
using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CRMLight.Core.Services;

public class EventoService(IGenericRepository<Evento> eventoRepository, IGenericRepository<EventoSocio> eventoSocioRepository, IGenericRepository<EventoCliente> eventoClienteRepository, AppDbContext context, TransactionService transactions, ILogger<EventoService>? logger = null)
{
    private readonly TransactionService _transactions = transactions;
    private readonly ILogger<EventoService>? _logger = logger;
    public async Task<List<Evento>> GetAllEventosAsync() => await eventoRepository.GetAllAsync();

    public async Task<Evento?> GetEventoByIdAsync(int id) => await eventoRepository.GetByIdAsync(id);

    public async Task<Evento> AddEventoAsync(Evento evento) => await eventoRepository.CreateAsync(evento);

    public async Task<(Evento evento, bool wasUpdated)> UpdateEventoAsync(Evento evento) => await eventoRepository.UpdateAsync(evento);

    public async Task<Evento?> DeleteEventoAsync(int id) => await eventoRepository.DeleteAsync(id);

    public async Task<List<Socio>> GetSociosForEventoAsync(int eventoId)
    {
        return await context.Set<EventoSocio>()
            .Where(es => es.EventoId == eventoId)
            .Include(es => es.Socio)
            .Select(es => es.Socio)
            .ToListAsync();
    }

    public async Task<List<Cliente>> GetClientesForEventoAsync(int eventoId)
    {
        return await context.Set<EventoCliente>()
            .Where(ec => ec.EventoId == eventoId)
            .Include(ec => ec.Cliente)
            .Select(ec => ec.Cliente)
            .ToListAsync();
    }

    public async Task AddSocioToEventoAsync(int eventoId, int socioId)
    {
        var exists = await context.Set<EventoSocio>()
            .AnyAsync(es => es.EventoId == eventoId && es.SocioId == socioId);
        if (exists) return;
        var eventoSocio = new EventoSocio { EventoId = eventoId, SocioId = socioId };
        await eventoSocioRepository.CreateAsync(eventoSocio);
    }

    public async Task AddClienteToEventoAsync(int eventoId, int clienteId)
    {
        var exists = await context.Set<EventoCliente>()
            .AnyAsync(ec => ec.EventoId == eventoId && ec.ClienteId == clienteId);
        if (exists) return;
        var eventoCliente = new EventoCliente { EventoId = eventoId, ClienteId = clienteId };
        await eventoClienteRepository.CreateAsync(eventoCliente);
    }

    public async Task RemoveSocioFromEventoAsync(int eventoId, int socioId)
    {
        var eventoSocio = await context.Set<EventoSocio>()
            .FirstOrDefaultAsync(es => es.EventoId == eventoId && es.SocioId == socioId);

        if (eventoSocio != null)
        {
            context.Set<EventoSocio>().Remove(eventoSocio);
            await context.SaveChangesAsync();
        }
    }

    public async Task RemoveClienteFromEventoAsync(int eventoId, int clienteId)
    {
        var eventoCliente = await context.Set<EventoCliente>()
            .FirstOrDefaultAsync(ec => ec.EventoId == eventoId && ec.ClienteId == clienteId);

        if (eventoCliente != null)
        {
            context.Set<EventoCliente>().Remove(eventoCliente);
            await context.SaveChangesAsync();
        }
    }

    // Event types
    public async Task<List<string>> GetAllEventoTiposAsync()
    {
        return await context.Set<EventoTipo>()
            .AsNoTracking()
            .Select(t => t.Nome)
            .OrderBy(n => n)
            .ToListAsync();
    }

    public async Task EnsureEventoTipoExistsAsync(string? nome)
    {
        if (string.IsNullOrWhiteSpace(nome)) return;
        var normalized = nome.Trim();
        var exists = await context.Set<EventoTipo>()
            .AnyAsync(t => t.Nome.ToLower() == normalized.ToLower());
        if (!exists)
        {
            context.Set<EventoTipo>().Add(new EventoTipo { Nome = normalized });
            await context.SaveChangesAsync();
        }
    }

    // Event incomes/expenses (lancamentos)
    public async Task<List<EventoLancamento>> GetLancamentosAsync(int eventoId)
    {
        return await context.Set<EventoLancamento>()
            .Where(l => l.EventoId == eventoId)
            .AsNoTracking()
            .OrderBy(l => l.DataLancamento)
            .ThenBy(l => l.ID)
            .ToListAsync();
    }

    public async Task<EventoLancamento> AddLancamentoAsync(EventoLancamento lancamento)
    {
        context.Set<EventoLancamento>().Add(lancamento);
        await context.SaveChangesAsync();
        
        // Create Transaction record(s) for all lancamentos with money
        // Note: If both Receita and Despesa are present, create TWO transactions to preserve both amounts
        if (lancamento.Receita != 0 || lancamento.Despesa != 0)
        {
            try
            {
                // Create income transaction if present
                if (lancamento.Receita > 0)
                {
                    var incomeTransaction = new Transaction
                    {
                        TransactionDate = lancamento.DataLancamento,
                        Type = TransactionType.EventIncome,
                        Description = $"Event: {lancamento.Nome}",
                        IncomeCents = lancamento.Receita,
                        ExpenseCents = 0,
                        EventoLancamentoId = lancamento.ID,
                        EventoId = lancamento.EventoId,
                        Notes = lancamento.Detalhes,
                        IsProjected = false,
                        CreatedUtc = DateTime.UtcNow,
                        ModifiedUtc = DateTime.UtcNow
                    };
                    await _transactions.CreateTransactionAsync(incomeTransaction);
                    _logger?.LogInformation("Created income Transaction {TransactionId} for EventoLancamento {LancamentoId}", incomeTransaction.ID, lancamento.ID);
                }
                
                // Create expense transaction if present
                if (lancamento.Despesa > 0)
                {
                    var expenseTransaction = new Transaction
                    {
                        TransactionDate = lancamento.DataLancamento,
                        Type = TransactionType.EventExpense,
                        Description = $"Event: {lancamento.Nome}",
                        IncomeCents = 0,
                        ExpenseCents = lancamento.Despesa,
                        EventoLancamentoId = lancamento.ID,
                        EventoId = lancamento.EventoId,
                        Notes = lancamento.Detalhes,
                        IsProjected = false,
                        CreatedUtc = DateTime.UtcNow,
                        ModifiedUtc = DateTime.UtcNow
                    };
                    await _transactions.CreateTransactionAsync(expenseTransaction);
                    _logger?.LogInformation("Created expense Transaction {TransactionId} for EventoLancamento {LancamentoId}", expenseTransaction.ID, lancamento.ID);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Failed to create Transaction(s) for EventoLancamento {LancamentoId}. Lancamento saved but Transaction missing!", lancamento.ID);
                // Don't fail the lancamento creation if Transaction fails
            }
        }
        
        return lancamento;
    }

    public async Task<(EventoLancamento lancamento, bool wasUpdated)> UpdateLancamentoAsync(EventoLancamento lancamento)
    {
        var existing = await context.Set<EventoLancamento>().FindAsync(lancamento.ID);
        if (existing is null)
        {
            return (await AddLancamentoAsync(lancamento), true);
        }

        if (existing.Nome == lancamento.Nome && existing.Detalhes == lancamento.Detalhes &&
            existing.Receita == lancamento.Receita && existing.Despesa == lancamento.Despesa &&
            existing.DataLancamento.Date == lancamento.DataLancamento.Date)
        {
            return (existing, false);
        }

        existing.Nome = lancamento.Nome;
        existing.Detalhes = lancamento.Detalhes;
        existing.Receita = lancamento.Receita;
        existing.Despesa = lancamento.Despesa;
        existing.DataLancamento = lancamento.DataLancamento;
        await context.SaveChangesAsync();
        
        // Update or create Transaction records
        // Note: If both Receita and Despesa present, we need TWO transactions
        if (lancamento.Receita != 0 || lancamento.Despesa != 0)
        {
            try
            {
                // Find ALL existing transactions for this lancamento
                var existingTransactions = await context.Set<Transaction>()
                    .Where(t => t.EventoLancamentoId == lancamento.ID)
                    .ToListAsync();
                
                var incomeTransaction = existingTransactions.FirstOrDefault(t => t.Type == TransactionType.EventIncome);
                var expenseTransaction = existingTransactions.FirstOrDefault(t => t.Type == TransactionType.EventExpense);
                
                // Handle income transaction
                if (lancamento.Receita > 0)
                {
                    if (incomeTransaction is not null)
                    {
                        // Update existing income transaction
                        incomeTransaction.TransactionDate = lancamento.DataLancamento;
                        incomeTransaction.Description = $"Event: {lancamento.Nome}";
                        incomeTransaction.IncomeCents = lancamento.Receita;
                        incomeTransaction.Notes = lancamento.Detalhes;
                        incomeTransaction.ModifiedUtc = DateTime.UtcNow;
                        await _transactions.UpdateTransactionAsync(incomeTransaction);
                        _logger?.LogInformation("Updated income Transaction {TransactionId} for EventoLancamento {LancamentoId}", incomeTransaction.ID, lancamento.ID);
                    }
                    else
                    {
                        // Create new income transaction
                        var newIncome = new Transaction
                        {
                            TransactionDate = lancamento.DataLancamento,
                            Type = TransactionType.EventIncome,
                            Description = $"Event: {lancamento.Nome}",
                            IncomeCents = lancamento.Receita,
                            ExpenseCents = 0,
                            EventoLancamentoId = lancamento.ID,
                            EventoId = lancamento.EventoId,
                            Notes = lancamento.Detalhes,
                            IsProjected = false,
                            CreatedUtc = DateTime.UtcNow,
                            ModifiedUtc = DateTime.UtcNow
                        };
                        await _transactions.CreateTransactionAsync(newIncome);
                        _logger?.LogInformation("Created income Transaction {TransactionId} for EventoLancamento {LancamentoId}", newIncome.ID, lancamento.ID);
                    }
                }
                else if (incomeTransaction is not null)
                {
                    // Receita removed - delete income transaction
                    await _transactions.DeleteTransactionAsync(incomeTransaction.ID);
                    _logger?.LogInformation("Deleted income Transaction {TransactionId} for EventoLancamento {LancamentoId}", incomeTransaction.ID, lancamento.ID);
                }
                
                // Handle expense transaction
                if (lancamento.Despesa > 0)
                {
                    if (expenseTransaction is not null)
                    {
                        // Update existing expense transaction
                        expenseTransaction.TransactionDate = lancamento.DataLancamento;
                        expenseTransaction.Description = $"Event: {lancamento.Nome}";
                        expenseTransaction.ExpenseCents = lancamento.Despesa;
                        expenseTransaction.Notes = lancamento.Detalhes;
                        expenseTransaction.ModifiedUtc = DateTime.UtcNow;
                        await _transactions.UpdateTransactionAsync(expenseTransaction);
                        _logger?.LogInformation("Updated expense Transaction {TransactionId} for EventoLancamento {LancamentoId}", expenseTransaction.ID, lancamento.ID);
                    }
                    else
                    {
                        // Create new expense transaction
                        var newExpense = new Transaction
                        {
                            TransactionDate = lancamento.DataLancamento,
                            Type = TransactionType.EventExpense,
                            Description = $"Event: {lancamento.Nome}",
                            IncomeCents = 0,
                            ExpenseCents = lancamento.Despesa,
                            EventoLancamentoId = lancamento.ID,
                            EventoId = lancamento.EventoId,
                            Notes = lancamento.Detalhes,
                            IsProjected = false,
                            CreatedUtc = DateTime.UtcNow,
                            ModifiedUtc = DateTime.UtcNow
                        };
                        await _transactions.CreateTransactionAsync(newExpense);
                        _logger?.LogInformation("Created expense Transaction {TransactionId} for EventoLancamento {LancamentoId}", newExpense.ID, lancamento.ID);
                    }
                }
                else if (expenseTransaction is not null)
                {
                    // Despesa removed - delete expense transaction
                    await _transactions.DeleteTransactionAsync(expenseTransaction.ID);
                    _logger?.LogInformation("Deleted expense Transaction {TransactionId} for EventoLancamento {LancamentoId}", expenseTransaction.ID, lancamento.ID);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Failed to update/create Transaction for EventoLancamento {LancamentoId}. Lancamento updated but Transaction may be stale!", lancamento.ID);
                // Don't fail the lancamento update if Transaction fails
            }
        }
        
        return (existing, true);
    }

    public async Task DeleteLancamentoAsync(int id)
    {
        var existing = await context.Set<EventoLancamento>().FindAsync(id);
        if (existing != null)
        {
            context.Set<EventoLancamento>().Remove(existing);
            await context.SaveChangesAsync();
        }
    }
}