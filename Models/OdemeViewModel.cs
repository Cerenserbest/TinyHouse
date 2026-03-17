namespace TinyHouseReservation.Models
{
    public class OdemeViewModel
    {
        public int RezervasyonID { get; set; }
        public string EvAdi { get; set; }
        public decimal EvFiyati { get; set; }
       
        public decimal ToplamTutar { get; set; }
    }
}
