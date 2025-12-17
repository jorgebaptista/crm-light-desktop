using CRMLight.Core.Data;
using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CRMLight.Core.Services;

public class EventoService(IGenericRepository<Evento> eventoRepository, AppDbContext context, TransactionService transactions, ReceiptService receiptService, ILogger<EventoService>? logger = null)
{
    private readonly TransactionService _transactions = transactions;
    private readonly ReceiptService _receiptService = receiptService;
    private readonly ILogger<EventoService>? _logger = logger;

    // ============================================================================
    // BASIC EVENTO CRUD
    // ============================================================================

    public async Task<List<Evento>> GetAllEventosAsync() => await eventoRepository.GetAllAsync();

    /// <summary>
    /// Gets all events where the specified person is NOT yet a participant (non-voided).
    /// Use this to populate the "Add to Event" dialog to prevent duplicate registrations.
    /// </summary>
    public async Task<List<Evento>> GetAvailableEventosForPersonAsync(int personId)
    {
        var allEvents = await eventoRepository.GetAllAsync();

        // Get event IDs where this person is already a participant (non-voided)
        var existingEventIds = await context.Set<EventoPerson>()
            .Where(ep => ep.PersonId == personId && !ep.IsVoided)
            .Select(ep => ep.EventoId)
            .ToListAsync();

        // Filter out events where person is already registered
        return [.. allEvents.Where(e => !existingEventIds.Contains(e.ID))];
    }

    public async Task<Evento?> GetEventoByIdAsync(int id) => await eventoRepository.GetByIdAsync(id);

    public async Task<Evento> AddEventoAsync(Evento evento) => await eventoRepository.CreateAsync(evento);

    public async Task<(Evento evento, bool wasUpdated)> UpdateEventoAsync(Evento evento) => await eventoRepository.UpdateAsync(evento);

    public async Task<Evento?> DeleteEventoAsync(int id) => await eventoRepository.DeleteAsync(id);

    // ============================================================================
    // EVENT TYPES
    // ============================================================================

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
            .AnyAsync(t => EF.Functions.Collate(t.Nome, "NOCASE") == normalized);
        if (!exists)
        {
            context.Set<EventoTipo>().Add(new EventoTipo { Nome = normalized });
            await context.SaveChangesAsync();
        }
    }

    // ============================================================================
    // EVENT LANCAMENTOS (Income/Expense Movements)
    // ============================================================================

    public async Task<List<EventoLancamento>> GetLancamentosAsync(int eventoId)
    {
        return await context.Set<EventoLancamento>()
            .Where(l => l.EventoId == eventoId)
            .AsNoTracking()
            .OrderBy(l => l.DataLancamento)
            .ThenBy(l => l.ID)
            .ToListAsync();
    }

    /// <summary>
    /// Retrieves the receipt ID associated with a specific lancamento.
    /// Used by UI flows that need the latest receipt metadata before stamping or regenerating files.
    /// </summary>
    public async Task<int?> GetReceiptIdForLancamentoAsync(int lancamentoId)
    {
        return await context.Set<EventoLancamento>()
            .Where(l => l.ID == lancamentoId)
            .Select(l => l.ReceiptId)
            .FirstOrDefaultAsync();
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
                    primaryTransactionId ??= expenseTransaction.ID;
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
            // Delete ALL associated transactions before deleting the lancamento
            var relatedTransactions = await context.Set<Transaction>()
                .Where(t => t.EventoLancamentoId == id)
                .ToListAsync();

            foreach (var transaction in relatedTransactions)
            {
                await _transactions.DeleteTransactionAsync(transaction.ID);
                _logger?.LogInformation("Deleted Transaction {TransactionId} associated with Lancamento {LancamentoId}", transaction.ID, id);
            }

            context.Set<EventoLancamento>().Remove(existing);
            await context.SaveChangesAsync();
            _logger?.LogInformation("Deleted EventoLancamento {LancamentoId}", id);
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

        if (lancamento is null)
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
    // PERSON-BASED PARTICIPANTS (New unified approach)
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
        // Check if participant already exists (non-voided)
        var existingParticipant = await context.Set<EventoPerson>()
            .FirstOrDefaultAsync(ep => ep.EventoId == eventoId && ep.PersonId == personId && !ep.IsVoided);

        if (existingParticipant is not null)
        {
            _logger?.LogWarning("Person {PersonId} is already a participant in event {EventoId}, returning existing participant", personId, eventoId);
            return existingParticipant; // Return existing participant instead of throwing
        }

        // If a voided participant exists, reactivate it instead of inserting a new row (to respect unique index)
        var voidedParticipant = await context.Set<EventoPerson>()
            .FirstOrDefaultAsync(ep => ep.EventoId == eventoId && ep.PersonId == personId && ep.IsVoided);

        // Get event and person details
        var evento = await eventoRepository.GetByIdAsync(eventoId);
        if (evento is null)
        {
            _logger?.LogError("Event {EventoId} not found", eventoId);
            throw new InvalidOperationException("Event not found");
        }

        var person = await context.Set<Person>().FindAsync(personId);
        if (person is null)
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

        if (voidedParticipant is not null)
        {
            // Reactivate existing participant row with a brand new transaction/receipt
            voidedParticipant.IsVoided = false;
            voidedParticipant.VoidedReason = null;
            voidedParticipant.VoidedAt = null;
            voidedParticipant.TransactionId = transaction.ID;
            voidedParticipant.Transaction = transaction;
            voidedParticipant.CreatedAt = DateTime.UtcNow;
            if (receipt?.ID is int rid)
            {
                voidedParticipant.ReceiptId = rid;
            }
            else
            {
                voidedParticipant.ReceiptId = null;
            }
            await context.SaveChangesAsync();

            _logger?.LogInformation("Reactivated voided participant {ParticipantId} with new transaction {TransactionId} and receipt {ReceiptId}",
                voidedParticipant.Id, transaction.ID, voidedParticipant.ReceiptId);
            return voidedParticipant;
        }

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

        if (participant is null)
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
        var participant = await context.Set<EventoPerson>().FindAsync(participantId)
            ?? throw new InvalidOperationException("Participant not found");

        participant.ReceiptId = receiptId;
        await context.SaveChangesAsync();

        _logger?.LogInformation("Updated person participant {ParticipantId} with receipt {ReceiptId}", participantId, receiptId);
    }

    /// <summary>
    /// Batch adds multiple participants to an event. Returns the count of participants added.
    /// Skips persons who are already participants (non-voided).
    /// </summary>
    /// <param name="eventoId">Event ID</param>
    /// <param name="personIds">List of person IDs to add</param>
    /// <returns>Tuple of (added count, skipped count)</returns>
    public async Task<(int Added, int Skipped)> AddPersonParticipantsBatchAsync(int eventoId, IEnumerable<int> personIds)
    {
        var evento = await eventoRepository.GetByIdAsync(eventoId)
            ?? throw new InvalidOperationException("Event not found");

        int added = 0;
        int skipped = 0;

        foreach (var personId in personIds)
        {
            try
            {
                // Check if already a participant (non-voided)
                var existingParticipant = await context.Set<EventoPerson>()
                    .FirstOrDefaultAsync(ep => ep.EventoId == eventoId && ep.PersonId == personId && !ep.IsVoided);

                if (existingParticipant is not null)
                {
                    skipped++;
                    continue;
                }

                // Add participant (no receipt)
                await AddPersonParticipantAsync(eventoId, personId, receipt: null);
                added++;
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Failed to add person {PersonId} to event {EventoId}", personId, eventoId);
                skipped++;
            }
        }

        // Update event date to now (last modified)
        evento.DataEvento = DateTime.Now;
        await context.SaveChangesAsync();

        _logger?.LogInformation("Batch added {Added} participants to event {EventoId} (skipped {Skipped})", added, eventoId, skipped);
        return (added, skipped);
    }

    /// <summary>
    /// Batch removes multiple participants from an event by voiding them.
    /// </summary>
    /// <param name="eventoId">Event ID</param>
    /// <param name="personIds">List of person IDs to remove</param>
    /// <param name="reason">Reason for removal</param>
    /// <returns>Tuple of (removed count, skipped count)</returns>
    public async Task<(int Removed, int Skipped)> RemovePersonParticipantsBatchAsync(int eventoId, IEnumerable<int> personIds, string reason = "Removed from event")
    {
        var evento = await eventoRepository.GetByIdAsync(eventoId)
            ?? throw new InvalidOperationException("Event not found");

        int removed = 0;
        int skipped = 0;

        foreach (var personId in personIds)
        {
            try
            {
                // Find active participant
                var participant = await context.Set<EventoPerson>()
                    .FirstOrDefaultAsync(ep => ep.EventoId == eventoId && ep.PersonId == personId && !ep.IsVoided);

                if (participant is null)
                {
                    skipped++;
                    continue;
                }

                // Void the participant
                await VoidPersonParticipantAsync(participant.Id, reason);
                removed++;
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Failed to remove person {PersonId} from event {EventoId}", personId, eventoId);
                skipped++;
            }
        }

        // Update event date to now (last modified)
        evento.DataEvento = DateTime.Now;
        await context.SaveChangesAsync();

        _logger?.LogInformation("Batch removed {Removed} participants from event {EventoId} (skipped {Skipped})", removed, eventoId, skipped);
        return (removed, skipped);
    }

    /// <summary>
    /// Synchronizes the participant list for an event based on selected person IDs.
    /// Adds new participants and removes existing ones not in the selected list.
    /// </summary>
    /// <param name="eventoId">Event ID</param>
    /// <param name="selectedPersonIds">Complete list of person IDs that should be participants</param>
    /// <returns>Summary of changes made</returns>
    public async Task<ParticipantSyncResult> SyncParticipantsAsync(int eventoId, IEnumerable<int> selectedPersonIds)
    {
        var selectedSet = new HashSet<int>(selectedPersonIds);

        // Get current non-voided participants
        var currentParticipants = await context.Set<EventoPerson>()
            .Where(ep => ep.EventoId == eventoId && !ep.IsVoided)
            .Select(ep => ep.PersonId)
            .ToListAsync();

        var currentSet = new HashSet<int>(currentParticipants);

        // Determine who to add and who to remove
        var toAdd = selectedSet.Except(currentSet).ToList();
        var toRemove = currentSet.Except(selectedSet).ToList();

        var result = new ParticipantSyncResult();

        // Add new participants
        if (toAdd.Count > 0)
        {
            var (added, _) = await AddPersonParticipantsBatchAsync(eventoId, toAdd);
            result.Added = added;
        }

        // Remove deselected participants
        if (toRemove.Count > 0)
        {
            var (removed, _) = await RemovePersonParticipantsBatchAsync(eventoId, toRemove, "Removed during participant sync");
            result.Removed = removed;
        }

        _logger?.LogInformation("Synced participants for event {EventoId}: added {Added}, removed {Removed}",
            eventoId, result.Added, result.Removed);

        return result;
    }

    // ============================================================================
    // EVENT FINANCES
    // ============================================================================

    /// <summary>
    /// Gets complete financial summary for an event including participant income and lancamento movements.
    /// Returns income (participant registrations + additional revenue) and expenses.
    /// </summary>
    public async Task<EventFinanceSummary> GetEventFinancesAsync(int eventoId)
    {
        // Get all non-voided transactions for this event
        var transactions = await context.Set<Transaction>()
            .Where(t => t.EventoId == eventoId && !t.IsVoided)
            .ToListAsync();

        // Participant income: EventIncome transactions linked to EventoPerson
        var participantIncome = transactions
            .Where(t => t.Type == TransactionType.EventIncome &&
                       context.Set<EventoPerson>().Any(ep => ep.TransactionId == t.ID))
            .Sum(t => t.IncomeCents);

        // Additional income: EventIncome transactions linked to EventoLancamento
        var additionalIncome = transactions
            .Where(t => t.Type == TransactionType.EventIncome && t.EventoLancamentoId.HasValue)
            .Sum(t => t.IncomeCents);

        // Total expenses: EventExpense transactions
        var totalExpenses = transactions
            .Where(t => t.Type == TransactionType.EventExpense)
            .Sum(t => t.ExpenseCents);

        var totalIncome = participantIncome + additionalIncome;
        var netBalance = totalIncome - totalExpenses;

        return new EventFinanceSummary
        {
            ParticipantIncomeCents = participantIncome,
            AdditionalIncomeCents = additionalIncome,
            TotalIncomeCents = totalIncome,
            TotalExpensesCents = totalExpenses,
            NetBalanceCents = netBalance
        };
    }

    /// <summary>
    /// Gets all transactions for an event with details for display (participants + lancamentos).
    /// Returns a unified list of all financial movements for the event.
    /// </summary>
    public async Task<List<EventTransactionDisplay>> GetEventTransactionsAsync(int eventoId)
    {
        List<EventTransactionDisplay> result = [];

        // Get participant transactions
        var participants = await context.Set<EventoPerson>()
            .Include(ep => ep.Person)
            .Include(ep => ep.Transaction)
                .ThenInclude(t => t != null ? t.Attachments : null!)
            .Include(ep => ep.Receipt)
                .ThenInclude(r => r != null ? r.Attachment : null!)
            .Where(ep => ep.EventoId == eventoId && ep.TransactionId.HasValue)
            .ToListAsync();

        foreach (var participant in participants)
        {
            if (participant.Transaction is null || participant.Person is null) continue;

            // Get receipt attachment info if receipt exists
            var receiptAttachment = participant.Receipt?.Attachment;

            result.Add(new EventTransactionDisplay
            {
                Date = participant.CreatedAt,
                Description = $"{participant.Person.NomeCompleto} - {(participant.Person.Status == PersonStatus.Socio ? "Sócio" : "Cliente")}",
                Type = "Participant",
                IncomeCents = participant.Transaction.IncomeCents,
                ExpenseCents = 0,
                IsVoided = participant.IsVoided || participant.Transaction.IsVoided,
                TransactionId = participant.Transaction.ID,
                ParticipantId = participant.Id,
                ReceiptId = participant.ReceiptId,
                ReceiptNumber = participant.Receipt?.Number,
                PersonId = participant.PersonId,
                Notes = participant.VoidedReason,
                HasAttachment = receiptAttachment != null,
                AttachmentPath = receiptAttachment?.FilePath,
                DriveFileId = receiptAttachment?.DriveFileId
            });
        }

        // Get lancamento transactions
        var lancamentos = await context.Set<EventoLancamento>()
            .Include(l => l.Receipt)
                .ThenInclude(r => r != null ? r.Attachment : null!)
            .Where(l => l.EventoId == eventoId)
            .ToListAsync();

        foreach (var lancamento in lancamentos)
        {
            // For lancamentos with income
            if (lancamento.Receita > 0)
            {
                var incomeTransaction = await context.Set<Transaction>()
                    .Include(t => t.Receipt)
                        .ThenInclude(r => r != null ? r.Attachment : null!)
                    .Include(t => t.Attachments)
                    .FirstOrDefaultAsync(t => t.EventoLancamentoId == lancamento.ID && t.Type == TransactionType.EventIncome);

                if (incomeTransaction != null)
                {
                    var receipt = lancamento.Receipt ?? incomeTransaction.Receipt;
                    var receiptAttachment = receipt?.Attachment ?? incomeTransaction.Receipt?.Attachment;

                    result.Add(new EventTransactionDisplay
                    {
                        Date = lancamento.DataLancamento,
                        Description = $"{lancamento.Nome} - Receita",
                        Notes = string.IsNullOrWhiteSpace(lancamento.Detalhes)
                            ? (lancamento.IsVoided ? lancamento.VoidedReason : null)
                            : (lancamento.IsVoided && !string.IsNullOrWhiteSpace(lancamento.VoidedReason)
                                ? $"{lancamento.Detalhes} — {lancamento.VoidedReason}"
                                : lancamento.Detalhes),
                        Type = "Income",
                        IncomeCents = incomeTransaction.IncomeCents,
                        ExpenseCents = 0,
                        IsVoided = lancamento.IsVoided || incomeTransaction.IsVoided,
                        TransactionId = incomeTransaction.ID,
                        LancamentoId = lancamento.ID,
                        HasAttachment = receiptAttachment != null,
                        AttachmentPath = receiptAttachment?.FilePath,
                        DriveFileId = receiptAttachment?.DriveFileId,
                        PersonId = receipt?.PersonId ?? incomeTransaction.PersonId,
                        ReceiptId = receipt?.ID,
                        ReceiptNumber = receipt?.Number
                    });
                }
            }

            // For lancamentos with expense
            if (lancamento.Despesa > 0)
            {
                var expenseTransaction = await context.Set<Transaction>()
                    .Include(t => t.Attachments)
                    .FirstOrDefaultAsync(t => t.EventoLancamentoId == lancamento.ID && t.Type == TransactionType.EventExpense);

                if (expenseTransaction != null)
                {
                    var firstAttachment = expenseTransaction.Attachments.FirstOrDefault();

                    result.Add(new EventTransactionDisplay
                    {
                        Date = lancamento.DataLancamento,
                        Description = $"{lancamento.Nome} - Despesa",
                        Notes = string.IsNullOrWhiteSpace(lancamento.Detalhes)
                            ? (lancamento.IsVoided ? lancamento.VoidedReason : null)
                            : (lancamento.IsVoided && !string.IsNullOrWhiteSpace(lancamento.VoidedReason)
                                ? $"{lancamento.Detalhes} — {lancamento.VoidedReason}"
                                : lancamento.Detalhes),
                        Type = "Expense",
                        IncomeCents = 0,
                        ExpenseCents = expenseTransaction.ExpenseCents,
                        IsVoided = lancamento.IsVoided || expenseTransaction.IsVoided,
                        TransactionId = expenseTransaction.ID,
                        LancamentoId = lancamento.ID,
                        HasAttachment = expenseTransaction.Attachments.Any(),
                        AttachmentPath = firstAttachment?.FilePath,
                        DriveFileId = firstAttachment?.DriveFileId
                    });
                }
            }
        }

        // Sort by date (most recent first)
        return [.. result.OrderByDescending(t => t.Date)];
    }
}

/// <summary>
/// Display model for event transaction in the UI.
/// </summary>
public record EventTransactionDisplay
{
    public DateTime Date { get; init; }
    public string Description { get; init; } = string.Empty;
    public string? Notes { get; init; }
    public string Type { get; init; } = string.Empty; // "Participant", "Income", "Expense"
    public int IncomeCents { get; init; }
    public int ExpenseCents { get; init; }
    public bool IsVoided { get; init; }
    public int TransactionId { get; init; }
    public int? LancamentoId { get; init; }
    public int? ParticipantId { get; init; }
    public int? PersonId { get; init; }
    public bool HasAttachment { get; init; }
    public string? AttachmentPath { get; init; }
    public string? DriveFileId { get; init; }
    public int? ReceiptId { get; init; }
    public string? ReceiptNumber { get; init; }
}

/// <summary>
/// Financial summary for an event.
/// </summary>
public record EventFinanceSummary
{
    /// <summary>
    /// Income from participant registrations (EventoPerson transactions).
    /// </summary>
    public int ParticipantIncomeCents { get; init; }

    /// <summary>
    /// Additional income from lancamentos (EventoLancamento transactions).
    /// </summary>
    public int AdditionalIncomeCents { get; init; }

    /// <summary>
    /// Total income (participant + additional).
    /// </summary>
    public int TotalIncomeCents { get; init; }

    /// <summary>
    /// Total expenses from lancamentos.
    /// </summary>
    public int TotalExpensesCents { get; init; }

    /// <summary>
    /// Net balance (total income - total expenses).
    /// </summary>
    public int NetBalanceCents { get; init; }
}

/// <summary>
/// Result of a participant sync operation.
/// </summary>
public record ParticipantSyncResult
{
    /// <summary>
    /// Number of participants added.
    /// </summary>
    public int Added { get; set; }

    /// <summary>
    /// Number of participants removed.
    /// </summary>
    public int Removed { get; set; }

    /// <summary>
    /// True if any changes were made.
    /// </summary>
    public bool HasChanges => Added > 0 || Removed > 0;
}