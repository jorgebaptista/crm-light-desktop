namespace CRMLight.Core.ViewModels
{
    public class SocioParticipantViewModel
    {
        public int SocioId { get; set; }
        public string NomeCompleto { get; set; } = string.Empty;
        public bool IsSelected { get; set; }
    }

    public class ClienteParticipantViewModel
    {
        public int ClienteId { get; set; }
        public string NomeCompleto { get; set; } = string.Empty;
        public bool IsSelected { get; set; }
    }
}