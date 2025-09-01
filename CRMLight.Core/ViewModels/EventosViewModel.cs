using CRMLight.Core.Models;
using CRMLight.Core.Services;
using System.ComponentModel;

namespace CRMLight.Core.ViewModels;

public class EventosViewModel(EventoService eventoService, SocioService socioService, ClienteService clienteService) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private List<Evento> _eventos = [];

    public List<Evento> Eventos
    {
        get => _eventos;
        private set
        {
            _eventos = value;
            OnPropertyChanged();
        }
    }

    private List<SocioSelection> _sociosList = [];

    public List<SocioSelection> SociosList
    {
        get => _sociosList;
        private set
        {
            _sociosList = value;
            OnPropertyChanged();
        }
    }

    private List<ClienteSelection> _clientesList = [];

    public List<ClienteSelection> ClientesList
    {
        get => _clientesList;
        private set
        {
            _clientesList = value;
            OnPropertyChanged();
        }
    }

    private int _currentEventoId;

    public async Task LoadEventosAsync()
    {
        Eventos = await eventoService.GetAllEventosAsync();
    }

    public async Task AddEventoAsync(Evento evento)
    {
        await eventoService.AddEventoAsync(evento);
        await LoadEventosAsync();
    }

    public async Task<(Evento evento, bool wasUpdated)> UpdateEventoAsync(Evento evento)
    {
        var result = await eventoService.UpdateEventoAsync(evento);
        await LoadEventosAsync();
        return result;
    }

    public async Task DeleteEventoAsync(int eventoId)
    {
        await eventoService.DeleteEventoAsync(eventoId);
        await LoadEventosAsync();
    }

    public async Task<Evento?> GetEventoByIdAsync(int id)
    {
        return await eventoService.GetEventoByIdAsync(id);
    }

    public async Task LoadParticipantsAsync(int eventoId)
    {
        _currentEventoId = eventoId;

        var allSocios = await socioService.GetAllSociosAsync();
        var allClientes = await clienteService.GetAllClientesAsync();

        var eventoSocios = await eventoService.GetSociosForEventoAsync(eventoId);
        var eventoClientes = await eventoService.GetClientesForEventoAsync(eventoId);

        SociosList = [.. allSocios.Select(s => new SocioSelection
        {
            ID = s.ID,
            NomeCompleto = s.NomeCompleto,
            IsSelected = eventoSocios.Any(es => es.ID == s.ID)
        })];

        ClientesList = [.. allClientes.Select(c => new ClienteSelection
        {
            ID = c.ID,
            NomeCompleto = c.NomeCompleto,
            IsSelected = eventoClientes.Any(ec => ec.ID == c.ID)
        })];
    }

    public async Task SaveParticipantsAsync()
    {
        // Remove all existing participants
        var existingSocios = await eventoService.GetSociosForEventoAsync(_currentEventoId);
        var existingClientes = await eventoService.GetClientesForEventoAsync(_currentEventoId);

        foreach (var socio in existingSocios)
        {
            await eventoService.RemoveSocioFromEventoAsync(_currentEventoId, socio.ID);
        }

        foreach (var cliente in existingClientes)
        {
            await eventoService.RemoveClienteFromEventoAsync(_currentEventoId, cliente.ID);
        }

        // Add selected participants
        foreach (var socio in SociosList.Where(s => s.IsSelected))
        {
            await eventoService.AddSocioToEventoAsync(_currentEventoId, socio.ID);
        }

        foreach (var cliente in ClientesList.Where(c => c.IsSelected))
        {
            await eventoService.AddClienteToEventoAsync(_currentEventoId, cliente.ID);
        }
    }

    protected virtual void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

public class SocioSelection
{
    public int ID { get; set; }
    public string NomeCompleto { get; set; } = string.Empty;
    public bool IsSelected { get; set; }
}

public class ClienteSelection
{
    public int ID { get; set; }
    public string NomeCompleto { get; set; } = string.Empty;
    public bool IsSelected { get; set; }
}