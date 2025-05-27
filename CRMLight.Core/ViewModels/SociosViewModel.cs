using CRMLight.Models;
using CRMLight.Services;
using System.Collections.ObjectModel;

namespace CRMLight.ViewModels
{
    public class SociosViewModel(SocioService socioService)
    {
        private readonly SocioService _socioService = socioService;
        public ObservableCollection<Socio> Socios { get; } = [];

        public async Task LoadSociosAsync()
        {
            Socios.Clear();
            var sociosList = await _socioService.GetAllSociosAsync();
            foreach (var socio in sociosList)
            {
                Socios.Add(socio);
            }
        }

        public async Task AddSocioAsync(Socio newSocio)
        {
            await _socioService.AddSocioAsync(newSocio);
            Socios.Add(newSocio);
        }

        public async Task DeleteSocioAsync(int id)
        {
            await _socioService.DeleteSocioAsync(id);
            var toRemove = Socios.FirstOrDefault(s => s.ID == id);
            if (toRemove != null) Socios.Remove(toRemove);
        }
    }
}

