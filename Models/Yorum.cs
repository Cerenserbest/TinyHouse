using System;
using System.ComponentModel.DataAnnotations;

namespace TinyHouseReservation.Models
{
    public class Yorum
    {
        public int YorumID { get; set; }

        [Required]
        public int EvID { get; set; }

        [Required]
        public int KiraciID { get; set; }

        [Range(1, 5, ErrorMessage = "Puan 1 ile 5 arasında olmalıdır.")]
        public int Puan { get; set; }

        [StringLength(500, ErrorMessage = "Yorum metni 500 karakteri geçemez.")]
        public string YorumMetni { get; set; }

        public DateTime YorumTarihi { get; set; }
        public int RezervasyonID { get; set; }
        public string? Yanit { get; set; }
        public Ev? Ev { get; set; } 

    }
}
