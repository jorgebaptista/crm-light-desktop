using CRMLight.Core.Data;
using CRMLight.Core.Models;
using CRMLight.Core.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CRMLight.Core.Services;

public class EventoService(IGenericRepository<Evento> eventoRepository, IGenericRepository<EventoSocio> eventoSocioRepository, IGenericRepository<EventoCliente> eventoClienteRepository, AppDbContext context)
{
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
