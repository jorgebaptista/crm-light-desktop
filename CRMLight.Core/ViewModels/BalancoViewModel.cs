using CRMLight.Models;
using CRMLight.Services;
using System.Collections.ObjectModel;

namespace CRMLight.ViewModels
{
    public class BalancoViewModel
    {
        private readonly BalancoService _balancoService;

        public ObservableCollection<BalancoEvento> BalancoEventos { get; } = new();
        public ObservableCollection<BalancoAnual> BalancoAnuais { get; } = new();

        public BalancoViewModel(BalancoService balancoService)
        {
            _balancoService = balancoService;
        }

        public async Task LoadBalancoEventosAsync()
        {
            BalancoEventos.Clear();
            var eventosList = await _balancoService.GetBalancoEventosAsync();
            foreach (var evento in eventosList)
            {
                BalancoEventos.Add(evento);
            }
        }

        public async Task LoadBalancoAnualAsync(int ano)
        {
            var balancoAnual = await _balancoService.GetBalancoAnualAsync(ano);
            if (balancoAnual != null)
            {
                BalancoAnuais.Clear();
                BalancoAnuais.Add(balancoAnual);
            }
        }
    }
}

