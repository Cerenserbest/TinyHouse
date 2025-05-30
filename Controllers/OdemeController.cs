using Microsoft.AspNetCore.Mvc;
using TinyHouseReservation.DataAccess;
using TinyHouseReservation.Models;
using TinyHouseReservations.DataAccess;

namespace TinyHouseReservations.Controllers
{
    public class OdemeController : Controller
    {
        private readonly OdemeRepository _repo = new OdemeRepository();
        private readonly RezervasyonRepository _rezervasyonRepo = new RezervasyonRepository();
        private readonly EvRepository _evRepo = new EvRepository(); // EvRepo eklendi

        // Ödeme sayfası gösterimi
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
                EvFiyati = ev.Fiyat
            };

            return View(model);
        }

        // Ödeme işlemi tamamlandığında
        [HttpPost]
        [ValidateAntiForgeryToken]

        public IActionResult OdemeTamamla(int rezervasyonId, OdemeModel odemeModel)
        {
            // Burada ödeme validasyon ve servis çağrısı yapılacak
            // Ödeme başarılı ise:

            _rezervasyonRepo.DurumGuncelle(rezervasyonId, "Onaylandi");
            _rezervasyonRepo.OdemeDurumuGuncelle(rezervasyonId, true);

            TempData["Mesaj"] = "Ödeme başarıyla tamamlandı.";

            return RedirectToAction("Gecmis", "Rezervasyon");
        }

        // Ev sahibinin yaptığı ödemeleri listeleme
        public IActionResult Index()
        {
            int? evSahibiID = HttpContext.Session.GetInt32("KullaniciID");
            if (evSahibiID == null)
                return RedirectToAction("Giris", "Kullanici");

            var odemeler = _repo.GetOdemelerByEvSahibiID(evSahibiID.Value);
            return View(odemeler);
        }
    }
}


