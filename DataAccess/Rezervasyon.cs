namespace TinyHouseReservation.Models
{
    public class Rezervasyon
    {
        public int RezervasyonID { get; set; }
        public int EvID { get; set; }

        public int KullaniciID { get; set; }
        public DateTime BaslangicTarihi { get; set; }
        public DateTime BitisTarihi { get; set; }
        public string Durum { get; set; }
        public bool OdemeDurumu { get; set; }
        public string EvBaslik { get; set; }  // set dışı kaldırıldı, public set
        public int? KiraciID { get; set; }    // Aynı şekilde
    }
}
