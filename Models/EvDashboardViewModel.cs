namespace TinyHouseReservation.Models
{
    public class EvDashboardViewModel
    {
        public int ToplamEv { get; set; }
        public int ToplamRezervasyon { get; set; }
        public int BekleyenRezervasyon { get; set; }
     
        public List<EvSahibiYorumViewModel> SonYorumlar { get; set; } = new();
        public List<GelirDetay> GelirListesi { get; set; }
        public decimal ToplamGelir { get; set; }
    }
}
