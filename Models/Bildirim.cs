namespace TinyHouseReservation.Models
{
    public class Bildirim
    {
        public int BildirimID { get; set; }
        public int AliciID { get; set; }
        public string Mesaj { get; set; }
        public DateTime Tarih { get; set; }
        public bool Okundu { get; set; }
    }
}