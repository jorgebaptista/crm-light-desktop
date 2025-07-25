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
        var eventoSocio = new EventoSocio { EventoId = eventoId, SocioId = socioId };
        await eventoSocioRepository.CreateAsync(eventoSocio);
    }

    public async Task AddClienteToEventoAsync(int eventoId, int clienteId)
    {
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
}