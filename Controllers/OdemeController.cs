using Microsoft.AspNetCore.Mvc;
using TinyHouseReservation.DataAccess;
using TinyHouseReservation.Models;
using TinyHouseReservation.DataAccess;
using Microsoft.Data.SqlClient;

namespace TinyHouseReservations.Controllers
{
    public class OdemeController : Controller
    {
        private readonly DatabaseHelper _db = new DatabaseHelper();
        private readonly OdemeRepository _repo = new OdemeRepository();
        private readonly RezervasyonRepository _rezervasyonRepo = new RezervasyonRepository();
        private readonly EvRepository _evRepo = new EvRepository(); 

        public IActionResult Index()
        {
            int? evSahibiID = HttpContext.Session.GetInt32("KullaniciID");
            if (evSahibiID == null)
            {
                TempData["Hata"] = "Lütfen giriş yapınız.";
                return RedirectToAction("Giris", "Kullanici");
            }

            var odemeler = _repo.GetOdemelerByEvSahibiID(evSahibiID.Value);
            return View(odemeler);
        }

        
        [HttpGet]
        public IActionResult OdemeSayfasi(int rezervasyonId)
        {
            var rezervasyon = _rezervasyonRepo.GetById(rezervasyonId);
            if (rezervasyon == null)
            {
                TempData["Hata"] = "Rezervasyon bulunamadı.";
                return RedirectToAction("Gecmis", "Rezervasyon");
            }

            var ev = _evRepo.GetById(rezervasyon.EvID);
            if (ev == null)
            {
                TempData["Hata"] = "Ev bilgisi bulunamadı.";
                return RedirectToAction("Gecmis", "Rezervasyon");
            }

            var model = new OdemeViewModel
            {
                RezervasyonID = rezervasyon.RezervasyonID,
                EvAdi = ev.Baslik,
                EvFiyati = ev.Fiyat,
                ToplamTutar = ev.Fiyat * (rezervasyon.BitisTarihi - rezervasyon.BaslangicTarihi).Days
            };

            return View(model);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult OdemeTamamla(int rezervasyonId)
        {
            int? kullaniciID = HttpContext.Session.GetInt32("KullaniciID");
            if (kullaniciID == null)
                return RedirectToAction("Giris", "Kullanici");

            var rezervasyon = _rezervasyonRepo.GetById(rezervasyonId);
            var ev = _evRepo.GetById(rezervasyon.EvID);

            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();

                
                var insertCmd = new SqlCommand(@"
            INSERT INTO Odeme (RezervasyonID, Tutar, OdemeTarihi, OdemeTipi, KullaniciID)
            VALUES (@RezervasyonID, @Tutar, @OdemeTarihi, @OdemeTipi, @KullaniciID)", conn);

                insertCmd.Parameters.AddWithValue("@RezervasyonID", rezervasyonId);
                insertCmd.Parameters.AddWithValue("@Tutar", rezervasyon.ToplamFiyat);
                insertCmd.Parameters.AddWithValue("@OdemeTarihi", DateTime.Now);
                insertCmd.Parameters.AddWithValue("@OdemeTipi", "Kart");
                insertCmd.Parameters.AddWithValue("@KullaniciID", kullaniciID.Value);
                insertCmd.ExecuteNonQuery();

                
                var updateCmd = new SqlCommand(@"
            UPDATE Rezervasyon
            SET OdemeDurumu = 1
            WHERE RezervasyonID = @RezervasyonID", conn);

                updateCmd.Parameters.AddWithValue("@RezervasyonID", rezervasyonId);
                updateCmd.ExecuteNonQuery();
            }

            TempData["Mesaj"] = "Ödeme başarıyla tamamlandı.";
            return RedirectToAction("Gecmis", "Rezervasyon");
        }



    }
}


