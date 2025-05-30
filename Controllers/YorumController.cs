using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using System;
using System.Linq;
using TinyHouseReservation.Models;
using TinyHouseReservations.DataAccess;

namespace TinyHouseReservations.Controllers
{
    public class YorumController : Controller
    {
        private readonly YorumRepository _yorumRepo = new YorumRepository();

        // GET: Yorum/Ekle?evId=...&rezervasyonId=...
        [HttpGet]
        public IActionResult Ekle(int evId, int rezervasyonId)
        {
            var model = new Yorum
            {
                EvID = evId,
                RezervasyonID = rezervasyonId
            };
            return View(model);
        }

        // POST: Yorum/Ekle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Ekle(Yorum model)
        {
            int? kullaniciID = HttpContext.Session.GetInt32("KullaniciID");
            if (kullaniciID == null)
            {
                TempData["Hata"] = "Lütfen giriş yapınız.";
                return RedirectToAction("Giris", "Kullanici");
            }

            model.KiraciID = kullaniciID.Value;

            if (!ModelState.IsValid)
            {
                var hatalar = string.Join(", ", ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage));

                ViewBag.HataMesaji = hatalar;
                return View(model);
            }

            model.YorumTarihi = DateTime.Now;

            string hataMesaji;
            bool sonuc = _yorumRepo.Ekle(model, out hataMesaji);

            if (!sonuc)
            {
                ModelState.AddModelError("", hataMesaji);
                ViewBag.HataMesaji = hataMesaji;
                return View(model);
            }

            TempData["Mesaj"] = "Yorumunuz başarıyla kaydedildi.";
            return RedirectToAction("Rezervasyonlarim", "Rezervasyon");
        }

        // GET: Yorum/Index?evId=...
        public IActionResult Index(int evId)
        {
            if (evId <= 0)
            {
                return BadRequest("Ev ID belirtilmedi.");
            }

            var yorumlar = _yorumRepo.GetByEvId(evId);
            ViewBag.EvID = evId;
            return View(yorumlar);
        }
    }
}
