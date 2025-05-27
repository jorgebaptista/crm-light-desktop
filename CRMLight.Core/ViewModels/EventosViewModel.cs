using CRMLight.Models;
using CRMLight.Services;
using System.Collections.ObjectModel;

namespace CRMLight.ViewModels
{
    public class EventosViewModel(EventoService eventoService, SocioService socioService, ClienteService clienteService)
    {
        private readonly EventoService _eventoService = eventoService;
        private readonly SocioService _socioService = socioService;
        private readonly ClienteService _clienteService = clienteService;
        public ObservableCollection<Evento> Eventos { get; } = [];

        public List<SocioParticipantViewModel> SociosList { get; private set; } = [];
        public List<ClienteParticipantViewModel> ClientesList { get; private set; } = [];

        public int CurrentEventoId { get; private set; }

        public async Task LoadEventosAsync()
        {
            Eventos.Clear();
            var eventosList = await _eventoService.GetAllEventosAsync();
            foreach (var evento in eventosList)
            {
                Eventos.Add(evento);
            }
        }

        public async Task AddEventoAsync(Evento newEvento)
        {
            await _eventoService.AddEventoAsync(newEvento);
            Eventos.Add(newEvento);
        }

        public async Task DeleteEventoAsync(int id)
        {
            await _eventoService.DeleteEventoAsync(id);
            var toRemove = Eventos.FirstOrDefault(s => s.ID == id);
            if (toRemove != null) Eventos.Remove(toRemove);
        }

        public async Task LoadParticipantsAsync(int eventoId)
        {
            CurrentEventoId = eventoId;

            var evento = await _eventoService.GetEventoWithParticipantsAsync(eventoId);
            if (evento == null) return;

            var allSocios = await _socioService.GetAllSociosAsync();
            SociosList = allSocios
                .ConvertAll(s => new SocioParticipantViewModel
                {
                    SocioId = s.ID,
                    NomeCompleto = s.NomeCompleto,
                    IsSelected = evento.EventoSocios.Any(es => es.SocioId == s.ID)
                });

            var allClientes = await _clienteService.GetAllClientesAsync();
            ClientesList = allClientes
                .ConvertAll(c => new ClienteParticipantViewModel
                {
                    ClienteId = c.ID,
                    NomeCompleto = c.NomeCompleto,
                    IsSelected = evento.EventoClientes.Any(ec => ec.ClienteId == c.ID)
                });
        }

        public async Task SaveParticipantsAsync()
        {
            await _eventoService.UpdateParticipantsAsync(CurrentEventoId, SociosList, ClientesList);
        }
    }
}

