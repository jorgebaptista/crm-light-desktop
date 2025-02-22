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
        public ObservableCollection<Socio> Socios { get; private set; } = new();

        public SociosViewModel()
        {
            throw new NotImplementedException();
        }

        public void LoadSocios()
        {
            throw new NotImplementedException();
        }

        public void AddNewSocio()
        {
            throw new NotImplementedException();
        }
    }
}
