using CRMLight.Models;
using CRMLight.Repositories;
using System.Linq.Expressions;

namespace CRMLight.Services
{
    public class EventoService(IGenericRepository<Evento> repository)
    {
        private readonly IGenericRepository<Evento> _repository = repository;

        public async Task<List<Evento>> GetAllEventosAsync()
        {
            return await _repository.GetAllAsync();
        }

        public async Task<Evento?> GetEventoByIdAsync(int id)
        {
            return await _repository.GetByIdAsync(id);
        }

        public async Task<Evento> AddEventoAsync(Evento evento)
        {
            return await _repository.CreateAsync(evento);
        }

        public async Task<Evento> UpdateEventoAsync(Evento evento)
        {
            return await _repository.UpdateAsync(evento);
        }

        public async Task<Evento?> DeleteEventoAsync(int id)
        {
            return await _repository.DeleteAsync(id);
        }

        public async Task<bool> EventoExistsAsync(Expression<Func<Evento, bool>> predicate)
        {
            return await _repository.ExistsAsync(predicate);
        }
    }
}
