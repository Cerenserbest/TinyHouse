namespace TinyHouseReservation.Models
{
    public class RezervasyonDetay
    {
        public int RezervasyonID { get; set; }
        public int EvID { get; set; }
        public double OrtalamaPuan { get; set; }  
        public string EvBaslik { get; set; }
        public string Konum { get; set; }
        public string KullaniciAdi { get; set; }
        public string KiraciAdSoyad { get; set; }
        public DateTime Baslangic { get; set; }
        public DateTime Bitis { get; set; }
        public string Durum { get; set; }
        public bool OdemeDurumu { get; set; }
       
    }
}
