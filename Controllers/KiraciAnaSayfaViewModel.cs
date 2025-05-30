using TinyHouseReservation.Models;

namespace TinyHouseKiraci.Controllers
{
    internal class KiraciAnaSayfaViewModel
    {
        public string KullaniciAdi { get; set; }
        public required List<RezervasyonDetay> SonRezervasyonlar { get; set; }
        public int ToplamRezervasyonSayisi { get; set; }
    }
}