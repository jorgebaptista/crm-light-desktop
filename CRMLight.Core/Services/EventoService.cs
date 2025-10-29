using CRMLight.Core.Data;
using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CRMLight.Core.Services;

public class EventoService(IGenericRepository<Evento> eventoRepository, IGenericRepository<EventoSocio> eventoSocioRepository, IGenericRepository<EventoCliente> eventoClienteRepository, AppDbContext context, TransactionService transactions, ReceiptService receiptService, ILogger<EventoService>? logger = null)
{
    private readonly TransactionService _transactions = transactions;
    private readonly ReceiptService _receiptService = receiptService;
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

    /// <summary>
    /// Gets all participants (sócios and clientes) for an event with their details, receipts, and transactions.
    /// </summary>
    public async Task<(List<EventoSocio> socios, List<EventoCliente> clientes)> GetParticipantsWithDetailsAsync(int eventoId)
    {
        var socios = await context.Set<EventoSocio>()
            .Where(es => es.EventoId == eventoId)
            .Include(es => es.Socio)
            .Include(es => es.Receipt)
            .ToListAsync();

        var clientes = await context.Set<EventoCliente>()
            .Where(ec => ec.EventoId == eventoId)
            .Include(ec => ec.Cliente)
            .Include(ec => ec.Receipt)
            .ToListAsync();

        return (socios, clientes);
    }

    /// <summary>
    /// Adds a sócio as a participant to an event. Creates a transaction and optional receipt.
    /// </summary>
    /// <param name="eventoId">Event ID</param>
    /// <param name="socioId">Sócio ID</param>
    /// <param name="receipt">Optional receipt to link. If null, no receipt is generated.</param>
    public async Task<EventoSocio> AddSocioParticipantAsync(int eventoId, int socioId, Receipt? receipt = null)
    {
        // Check if participant already exists
        var exists = await context.Set<EventoSocio>()
            .AnyAsync(es => es.EventoId == eventoId && es.SocioId == socioId && !es.IsVoided);

        if (exists)
        {
            _logger?.LogWarning("Sócio {SocioId} is already a participant in event {EventoId}", socioId, eventoId);
            throw new InvalidOperationException("Participant already registered for this event");
        }

        // Get event and socio details
        var evento = await eventoRepository.GetByIdAsync(eventoId);
        if (evento == null)
        {
            _logger?.LogError("Event {EventoId} not found", eventoId);
            throw new InvalidOperationException("Event not found");
        }

        var socio = await context.Set<Socio>().FindAsync(socioId);
        if (socio == null)
        {
            _logger?.LogError("Sócio {SocioId} not found", socioId);
            throw new InvalidOperationException("Sócio not found");
        }

        // Create transaction for the income
        var transaction = new Transaction
        {
            TransactionDate = DateTime.UtcNow,
            IncomeCents = evento.PrecoSocio,
            ExpenseCents = 0,
            Type = TransactionType.EventIncome,
            Description = $"{evento.NomeEvento} - {socio.NomeCompleto}",
            SocioId = socioId,
            EventoId = eventoId
        };
        context.Set<Transaction>().Add(transaction);
        await context.SaveChangesAsync(); // Save to get transaction ID

        // Create participant entry
        var eventoSocio = new EventoSocio
        {
            EventoId = eventoId,
            SocioId = socioId,
            TransactionId = transaction.ID,
            ReceiptId = receipt?.ID,
            CreatedAt = DateTime.UtcNow
        };

        await eventoSocioRepository.CreateAsync(eventoSocio);

        _logger?.LogInformation("Added sócio {SocioId} as participant to event {EventoId} with transaction {TransactionId}",
            socioId, eventoId, transaction.ID);

        return eventoSocio;
    }

    /// <summary>
    /// Adds a cliente as a participant to an event. Creates a transaction and optional receipt.
    /// </summary>
    /// <param name="eventoId">Event ID</param>
    /// <param name="clienteId">Cliente ID</param>
    /// <param name="receipt">Optional receipt to link. If null, no receipt is generated.</param>
    public async Task<EventoCliente> AddClienteParticipantAsync(int eventoId, int clienteId, Receipt? receipt = null)
    {
        // Check if participant already exists
        var exists = await context.Set<EventoCliente>()
            .AnyAsync(ec => ec.EventoId == eventoId && ec.ClienteId == clienteId && !ec.IsVoided);

        if (exists)
        {
            _logger?.LogWarning("Cliente {ClienteId} is already a participant in event {EventoId}", clienteId, eventoId);
            throw new InvalidOperationException("Participant already registered for this event");
        }

        // Get event and cliente details
        var evento = await eventoRepository.GetByIdAsync(eventoId);
        if (evento == null)
        {
            _logger?.LogError("Event {EventoId} not found", eventoId);
            throw new InvalidOperationException("Event not found");
        }

        var cliente = await context.Set<Cliente>().FindAsync(clienteId);
        if (cliente == null)
        {
            _logger?.LogError("Cliente {ClienteId} not found", clienteId);
            throw new InvalidOperationException("Cliente not found");
        }

        // Create transaction for the income
        var transaction = new Transaction
        {
            TransactionDate = DateTime.UtcNow,
            IncomeCents = evento.PrecoCliente,
            ExpenseCents = 0,
            Type = TransactionType.EventIncome,
            Description = $"{evento.NomeEvento} - {cliente.NomeCompleto}",
            ClienteId = clienteId,
            EventoId = eventoId
        };
        context.Set<Transaction>().Add(transaction);
        await context.SaveChangesAsync(); // Save to get transaction ID

        // Create participant entry
        var eventoCliente = new EventoCliente
        {
            EventoId = eventoId,
            ClienteId = clienteId,
            TransactionId = transaction.ID,
            ReceiptId = receipt?.ID,
            CreatedAt = DateTime.UtcNow
        };

        await eventoClienteRepository.CreateAsync(eventoCliente);

        _logger?.LogInformation("Added cliente {ClienteId} as participant to event {EventoId} with transaction {TransactionId}",
            clienteId, eventoId, transaction.ID);

        return eventoCliente;
    }

    /// <summary>
    /// Voids a sócio participant. Also deletes the associated transaction and voids the receipt if they exist.
    /// </summary>
    /// <param name="participantId">EventoSocio ID</param>
    /// <param name="reason">Reason for voiding</param>
    public async Task VoidSocioParticipantAsync(int participantId, string reason)
    {
        var participant = await context.Set<EventoSocio>()
            .Include(es => es.Receipt)
            .FirstOrDefaultAsync(es => es.Id == participantId);

        if (participant == null)
        {
            _logger?.LogError("Sócio participant {ParticipantId} not found", participantId);
            throw new InvalidOperationException("Participant not found");
        }

        if (participant.IsVoided)
        {
            _logger?.LogWarning("Sócio participant {ParticipantId} is already voided", participantId);
            return;
        }

        // Void the participant
        participant.IsVoided = true;
        participant.VoidedReason = reason;
        participant.VoidedAt = DateTime.UtcNow;

        // Void the transaction if it exists
        if (participant.TransactionId.HasValue)
        {
            await _transactions.VoidTransactionAsync(participant.TransactionId.Value, reason);
        }

        // Void the receipt if it exists
        if (participant.ReceiptId.HasValue)
        {
            await _receiptService.MarkVoidedAsync(participant.ReceiptId.Value, $"Participant voided: {reason}");
        }

        await context.SaveChangesAsync();

        _logger?.LogInformation("Voided sócio participant {ParticipantId} with reason: {Reason}", participantId, reason);
    }

    /// <summary>
    /// Voids a cliente participant. Also deletes the associated transaction and voids the receipt if they exist.
    /// </summary>
    /// <param name="participantId">EventoCliente ID</param>
    /// <param name="reason">Reason for voiding</param>
    public async Task VoidClienteParticipantAsync(int participantId, string reason)
    {
        var participant = await context.Set<EventoCliente>()
            .Include(ec => ec.Receipt)
            .FirstOrDefaultAsync(ec => ec.Id == participantId);

        if (participant == null)
        {
            _logger?.LogError("Cliente participant {ParticipantId} not found", participantId);
            throw new InvalidOperationException("Participant not found");
        }

        if (participant.IsVoided)
        {
            _logger?.LogWarning("Cliente participant {ParticipantId} is already voided", participantId);
            return;
        }

        // Void the participant
        participant.IsVoided = true;
        participant.VoidedReason = reason;
        participant.VoidedAt = DateTime.UtcNow;

        // Void the transaction if it exists
        if (participant.TransactionId.HasValue)
        {
            await _transactions.VoidTransactionAsync(participant.TransactionId.Value, reason);
        }

        // Void the receipt if it exists
        if (participant.ReceiptId.HasValue)
        {
            await _receiptService.MarkVoidedAsync(participant.ReceiptId.Value, $"Participant voided: {reason}");
        }

        await context.SaveChangesAsync();

        _logger?.LogInformation("Voided cliente participant {ParticipantId} with reason: {Reason}", participantId, reason);
    }

    /// <summary>
    /// Updates a socio participant with a receipt ID (for generating receipts later).
    /// </summary>
    public async Task UpdateSocioParticipantReceiptAsync(int participantId, int receiptId)
    {
        var participant = await context.Set<EventoSocio>().FindAsync(participantId);
        if (participant == null)
        {
            throw new InvalidOperationException("Participant not found");
        }

        participant.ReceiptId = receiptId;
        await context.SaveChangesAsync();

        _logger?.LogInformation("Updated socio participant {ParticipantId} with receipt {ReceiptId}", participantId, receiptId);
    }

    /// <summary>
    /// Updates a cliente participant with a receipt ID (for generating receipts later).
    /// </summary>
    public async Task UpdateClienteParticipantReceiptAsync(int participantId, int receiptId)
    {
        var participant = await context.Set<EventoCliente>().FindAsync(participantId);
        if (participant == null)
        {
            throw new InvalidOperationException("Participant not found");
        }

        participant.ReceiptId = receiptId;
        await context.SaveChangesAsync();

        _logger?.LogInformation("Updated cliente participant {ParticipantId} with receipt {ReceiptId}", participantId, receiptId);
    }

    // Legacy methods - kept for backward compatibility but marked as obsolete
    // TODO: Remove these methods before v1.0 release - only kept for test backward compatibility during development
    // No active code uses these methods (verified 2025-10-28)

    [Obsolete("Use AddSocioParticipantAsync instead. This method does not create transactions or support receipts.")]
    public async Task AddSocioToEventoAsync(int eventoId, int socioId)
    {
        var exists = await context.Set<EventoSocio>()
            .AnyAsync(es => es.EventoId == eventoId && es.SocioId == socioId);
        if (exists) return;
        var eventoSocio = new EventoSocio { EventoId = eventoId, SocioId = socioId };
        await eventoSocioRepository.CreateAsync(eventoSocio);
    }

    [Obsolete("Use AddClienteParticipantAsync instead. This method does not create transactions or support receipts.")]
    public async Task AddClienteToEventoAsync(int eventoId, int clienteId)
    {
        var exists = await context.Set<EventoCliente>()
            .AnyAsync(ec => ec.EventoId == eventoId && ec.ClienteId == clienteId);
        if (exists) return;
        var eventoCliente = new EventoCliente { EventoId = eventoId, ClienteId = clienteId };
        await eventoClienteRepository.CreateAsync(eventoCliente);
    }

    [Obsolete("Use VoidSocioParticipantAsync instead. This method hard-deletes and does not support voiding.")]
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

    [Obsolete("Use VoidClienteParticipantAsync instead. This method hard-deletes and does not support voiding.")]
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
                int? primaryTransactionId = null;

                // Create income transaction if present
                if (lancamento.Receita > 0)
                {
                    var incomeTransaction = new Transaction
                    {
                        TransactionDate = lancamento.DataLancamento,
                        Type = TransactionType.EventIncome,
                        Description = lancamento.Nome,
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
                    primaryTransactionId = incomeTransaction.ID;
                    _logger?.LogInformation("Created income Transaction {TransactionId} for EventoLancamento {LancamentoId}", incomeTransaction.ID, lancamento.ID);
                }

                // Create expense transaction if present
                if (lancamento.Despesa > 0)
                {
                    var expenseTransaction = new Transaction
                    {
                        TransactionDate = lancamento.DataLancamento,
                        Type = TransactionType.EventExpense,
                        Description = lancamento.Nome,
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
                    // If no income transaction, store expense transaction ID
                    if (primaryTransactionId == null)
                        primaryTransactionId = expenseTransaction.ID;
                    _logger?.LogInformation("Created expense Transaction {TransactionId} for EventoLancamento {LancamentoId}", expenseTransaction.ID, lancamento.ID);
                }

                // Store primary transaction ID back to lancamento
                if (primaryTransactionId.HasValue)
                {
                    lancamento.TransactionId = primaryTransactionId.Value;
                    await context.SaveChangesAsync();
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
                        incomeTransaction.Description = lancamento.Nome;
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
                            Description = lancamento.Nome,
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
                        expenseTransaction.Description = lancamento.Nome;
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
                            Description = lancamento.Nome,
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

    /// <summary>
    /// Voids an event financial movement (lancamento). Also voids all associated transactions and receipts.
    /// </summary>
    /// <param name="lancamentoId">EventoLancamento ID</param>
    /// <param name="reason">Reason for voiding</param>
    public async Task VoidLancamentoAsync(int lancamentoId, string reason)
    {
        var lancamento = await context.Set<EventoLancamento>()
            .FirstOrDefaultAsync(l => l.ID == lancamentoId);

        if (lancamento == null)
        {
            _logger?.LogError("Lancamento {LancamentoId} not found", lancamentoId);
            throw new InvalidOperationException($"Lancamento {lancamentoId} not found");
        }

        if (lancamento.IsVoided)
        {
            _logger?.LogWarning("Lancamento {LancamentoId} is already voided", lancamentoId);
            return;
        }

        // Mark lancamento as voided
        lancamento.IsVoided = true;
        lancamento.VoidedReason = reason;
        lancamento.VoidedAt = DateTime.UtcNow;

        // Void ALL associated transactions (lancamentos can have both income and expense)
        var relatedTransactions = await context.Set<Transaction>()
            .Where(t => t.EventoLancamentoId == lancamentoId)
            .ToListAsync();

        foreach (var transaction in relatedTransactions)
        {
            await _transactions.VoidTransactionAsync(transaction.ID, reason);
            _logger?.LogInformation("Voided Transaction {TransactionId} associated with Lancamento {LancamentoId}", transaction.ID, lancamentoId);
        }

        // Void the receipt if it exists
        if (lancamento.ReceiptId.HasValue)
        {
            await _receiptService.MarkVoidedAsync(lancamento.ReceiptId.Value, $"Lancamento voided: {reason}");
            _logger?.LogInformation("Voided Receipt {ReceiptId} associated with Lancamento {LancamentoId}", lancamento.ReceiptId.Value, lancamentoId);
        }

        await context.SaveChangesAsync();
        _logger?.LogInformation("Voided EventoLancamento {LancamentoId} with reason: {Reason}", lancamentoId, reason);
    }

    // ============================================================================
    // PERSON-BASED METHODS (New unified approach)
    // ============================================================================

    /// <summary>
    /// Gets all Person participants for an event with their details, receipts, and transactions.
    /// </summary>
    public async Task<List<EventoPerson>> GetPersonParticipantsWithDetailsAsync(int eventoId)
    {
        return await context.Set<EventoPerson>()
            .Where(ep => ep.EventoId == eventoId)
            .Include(ep => ep.Person)
            .Include(ep => ep.Receipt)
            .ToListAsync();
    }

    /// <summary>
    /// Adds a Person as a participant to an event. Creates a transaction and optional receipt.
    /// Price is determined by Person's status (Socio gets PrecoSocio, others get PrecoCliente).
    /// </summary>
    /// <param name="eventoId">Event ID</param>
    /// <param name="personId">Person ID</param>
    /// <param name="receipt">Optional receipt to link. If null, no receipt is generated.</param>
    public async Task<EventoPerson> AddPersonParticipantAsync(int eventoId, int personId, Receipt? receipt = null)
    {
        // Check if participant already exists
        var exists = await context.Set<EventoPerson>()
            .AnyAsync(ep => ep.EventoId == eventoId && ep.PersonId == personId && !ep.IsVoided);

        if (exists)
        {
            _logger?.LogWarning("Person {PersonId} is already a participant in event {EventoId}", personId, eventoId);
            throw new InvalidOperationException("Participant already registered for this event");
        }

        // Get event and person details
        var evento = await eventoRepository.GetByIdAsync(eventoId);
        if (evento == null)
        {
            _logger?.LogError("Event {EventoId} not found", eventoId);
            throw new InvalidOperationException("Event not found");
        }

        var person = await context.Set<Person>().FindAsync(personId);
        if (person == null)
        {
            _logger?.LogError("Person {PersonId} not found", personId);
            throw new InvalidOperationException("Person not found");
        }

        // Determine price based on Person status (Socio gets member price, others get client price)
        int priceCents = person.IsSocio ? evento.PrecoSocio : evento.PrecoCliente;

        // Create transaction for the income
        var transaction = new Transaction
        {
            TransactionDate = DateTime.UtcNow,
            IncomeCents = priceCents,
            ExpenseCents = 0,
            Type = TransactionType.EventIncome,
            Description = $"{evento.NomeEvento} - {person.NomeCompleto}",
            PersonId = personId,
            EventoId = eventoId
        };
        context.Set<Transaction>().Add(transaction);
        await context.SaveChangesAsync(); // Save to get transaction ID

        // Create participant entry
        var eventoPerson = new EventoPerson
        {
            EventoId = eventoId,
            PersonId = personId,
            TransactionId = transaction.ID,
            ReceiptId = receipt?.ID,
            CreatedAt = DateTime.UtcNow
        };

        context.Set<EventoPerson>().Add(eventoPerson);
        await context.SaveChangesAsync();

        _logger?.LogInformation("Added person {PersonId} (Status: {Status}) as participant to event {EventoId} with transaction {TransactionId} for {PriceCents} cents",
            personId, person.Status, eventoId, transaction.ID, priceCents);

        return eventoPerson;
    }

    /// <summary>
    /// Voids a Person participant. Also voids the associated transaction and receipt if they exist.
    /// </summary>
    /// <param name="participantId">EventoPerson ID</param>
    /// <param name="reason">Reason for voiding</param>
    public async Task VoidPersonParticipantAsync(int participantId, string reason)
    {
        var participant = await context.Set<EventoPerson>()
            .Include(ep => ep.Receipt)
            .FirstOrDefaultAsync(ep => ep.Id == participantId);

        if (participant == null)
        {
            _logger?.LogError("Person participant {ParticipantId} not found", participantId);
            throw new InvalidOperationException("Participant not found");
        }

        if (participant.IsVoided)
        {
            _logger?.LogWarning("Person participant {ParticipantId} is already voided", participantId);
            return;
        }

        // Void the participant
        participant.IsVoided = true;
        participant.VoidedReason = reason;
        participant.VoidedAt = DateTime.UtcNow;

        // Void the transaction if it exists
        if (participant.TransactionId.HasValue)
        {
            await _transactions.VoidTransactionAsync(participant.TransactionId.Value, reason);
        }

        // Void the receipt if it exists
        if (participant.ReceiptId.HasValue)
        {
            await _receiptService.MarkVoidedAsync(participant.ReceiptId.Value, $"Participant voided: {reason}");
        }

        await context.SaveChangesAsync();

        _logger?.LogInformation("Voided person participant {ParticipantId} with reason: {Reason}", participantId, reason);
    }

    /// <summary>
    /// Updates a Person participant with a receipt ID (for generating receipts later).
    /// </summary>
    public async Task UpdatePersonParticipantReceiptAsync(int participantId, int receiptId)
    {
        var participant = await context.Set<EventoPerson>().FindAsync(participantId);
        if (participant == null)
        {
            throw new InvalidOperationException("Participant not found");
        }

        participant.ReceiptId = receiptId;
        await context.SaveChangesAsync();

        _logger?.LogInformation("Updated person participant {ParticipantId} with receipt {ReceiptId}", participantId, receiptId);
    }
}