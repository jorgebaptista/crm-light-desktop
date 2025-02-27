using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CRMLight.Models;
using System.Collections.ObjectModel;


namespace CRMLight.ViewModels
{
    public class SociosViewModel
    {
        public ObservableCollection<Socio> Socios { get; } = [];
        public Socio NewSocio { get; }

        public SociosViewModel()
        {
            NewSocio = new Socio();
            LoadSocios();
        }

        public void LoadSocios()
        {
            Socios.Clear();
        }

        public void AddNewSocio()
        {
            throw new NotImplementedException();
        }
    }
}
