namespace TinyHouseReservation.Models
{
    public class OdemeDetay
    {
        public int OdemeID { get; set; }
        public string EvBaslik { get; set; }
        public decimal Tutar { get; set; }
        public decimal ToplamFiyat { get; set; }
        public DateTime OdemeTarihi { get; set; }
        public string OdemeTipi { get; set; }
    }

}
