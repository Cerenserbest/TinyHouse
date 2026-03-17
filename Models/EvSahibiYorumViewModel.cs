using System;

namespace TinyHouseReservation.Models
{
    public class EvSahibiYorumViewModel
    {
        public int YorumID { get; set; }
        public string YorumMetni { get; set; }
        public int Puan { get; set; }
        public DateTime YorumTarihi { get; set; }
        public string? Yanit { get; set; }
        public string EvBaslik { get; set; }
    }
}
