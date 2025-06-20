using CRMLight.Data;
using CRMLight.Models;
using CRMLight.Repositories;
using CRMLight.ViewModels;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace CRMLight.Services
{
    public class EventoService(IGenericRepository<Evento> repository, AppDbContext dbContext)
    {
        private readonly IGenericRepository<Evento> _repository = repository;
        private readonly AppDbContext _db = dbContext;

        public async Task<List<Evento>> GetAllEventosAsync() => await _repository.GetAllAsync();

        public async Task<Evento?> GetEventoByIdAsync(int id) => await _repository.GetByIdAsync(id);

        public async Task<Evento> AddEventoAsync(Evento evento) => await _repository.CreateAsync(evento);

        public async Task<Evento> UpdateEventoAsync(Evento evento) => await _repository.UpdateAsync(evento);

        public async Task<Evento?> DeleteEventoAsync(int id) => await _repository.DeleteAsync(id);

        public async Task<bool> EventoExistsAsync(Expression<Func<Evento, bool>> predicate) => await _repository.ExistsAsync(predicate);

        public async Task<Evento?> GetEventoWithParticipantsAsync(int id)
        {
            return await _db.Eventos
                .Include(e => e.EventoSocios)
                .Include(e => e.EventoClientes)
                .FirstOrDefaultAsync(e => e.ID == id);
        }

        public async Task UpdateParticipantsAsync(
            int eventoId,
            List<SocioParticipantViewModel> socioVMs,
            List<ClienteParticipantViewModel> clienteVMs)
        {
            var evento = await GetEventoWithParticipantsAsync(eventoId);

            if (evento == null) return;

            foreach (var es in evento.EventoSocios.ToList())
            {
                var match = socioVMs.FirstOrDefault(vm => vm.SocioId == es.SocioId);
                if (match?.IsSelected != true)
                {
                    _db.EventoSocios.Remove(es);
                }
            }
            foreach (var vm in socioVMs.Where(vm => vm.IsSelected))
            {
                var alreadyInList = evento.EventoSocios.Any(es => es.SocioId == vm.SocioId);
                if (!alreadyInList)
                {
                    _db.EventoSocios.Add(new EventoSocio
                    {
                        EventoId = eventoId,
                        SocioId = vm.SocioId
                    });
                }
            }

            foreach (var ec in evento.EventoClientes.ToList())
            {
                var match = clienteVMs.FirstOrDefault(vm => vm.ClienteId == ec.ClienteId);
                if (match?.IsSelected != true)
                {
                    _db.EventoClientes.Remove(ec);
                }
            }
            foreach (var vm in clienteVMs.Where(vm => vm.IsSelected))
            {
                var alreadyInList = evento.EventoClientes.Any(ec => ec.ClienteId == vm.ClienteId);
                if (!alreadyInList)
                {
                    _db.EventoClientes.Add(new EventoCliente
                    {
                        EventoId = eventoId,
                        ClienteId = vm.ClienteId
                    });
                }
            }

            await _db.SaveChangesAsync();
        }
    }
}