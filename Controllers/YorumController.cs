using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using System;
using System.Linq;
using TinyHouseReservation.Models;
using TinyHouseReservation.DataAccess;

namespace TinyHouseReservations.Controllers
{
    public class YorumController : Controller
    {
        private readonly YorumRepository _yorumRepo;
        private readonly EvRepository _evRepo;

        
        public YorumController()
        {
            _yorumRepo = new YorumRepository();
            _evRepo = new EvRepository();
        }
        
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

            
            var evRepo = new EvRepository();
            var ev = evRepo.GetById(model.EvID);

            if (ev == null)
            {
                TempData["Hata"] = "Ev bulunamadı.";
                return RedirectToAction("Index", "Home");
            }

            if (ev.EvSahibiID == kullaniciID.Value)
            {
                TempData["Hata"] = "Kendi evinize yorum/puan veremezsiniz.";
                return RedirectToAction("Index", "Home");
            }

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

        
        public IActionResult Index(int? evId)
        {
            if (evId == null || evId <= 0)
            {
                return Content("HATA: evId boş geldi"); 
            }

            var yorumlar = _yorumRepo.GetByEvId(evId.Value);
            ViewBag.EvID = evId.Value;
            return View(yorumlar);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Yanitla(int YorumID, string Yanit)
        {
            var yorum = _yorumRepo.GetById(YorumID);
            if (yorum == null)
            {
                TempData["Hata"] = "Yorum bulunamadı.";
                return RedirectToAction("EvSahibiYorumlar");
            }

            yorum.Yanit = Yanit;
            _yorumRepo.Update(yorum);

            TempData["Mesaj"] = "Yanıt başarıyla eklendi.";
            return RedirectToAction("Index", "Ev");

        }

        public IActionResult EvSahibiYorumlar()
        {
            int? evSahibiID = HttpContext.Session.GetInt32("KullaniciID");
            if (evSahibiID == null)
            {
                TempData["Hata"] = "Lütfen giriş yapınız.";
                return RedirectToAction("Giris", "Kullanici");
            }

            var yorumlar = _yorumRepo.GetYorumlarByEvSahibiID(evSahibiID.Value);
            return View("EvSahibiYorumlar", yorumlar); 
        }

    }
}
