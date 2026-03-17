using Microsoft.AspNetCore.Mvc;
using TinyHouseReservation.DataAccess;
using TinyHouseReservation.Models;

namespace TinyHouseReservation.Controllers
{
    public class KullaniciController : Controller
    {
        private readonly KullaniciRepository _repo = new KullaniciRepository();

        
        public IActionResult Index()
        {
            var kullanicilar = _repo.GetAll();
            return View(kullanicilar);
        }

        
        [HttpGet]
        public IActionResult Kayit()
        {
            return View();
        }

        
        [HttpGet]
        public IActionResult Giris()
        {
            return View();
        }

        
        [HttpPost]
        public IActionResult Giris(string email, string sifre)
        {
            var kullanici = _repo.GirisYap(email, sifre);

            if (kullanici != null)
            {
                HttpContext.Session.SetInt32("KullaniciID", kullanici.KullaniciID);
                HttpContext.Session.SetString("AdSoyad", kullanici.Ad + " " + kullanici.Soyad);
                HttpContext.Session.SetInt32("RolID", kullanici.RolID);

                switch (kullanici.RolID)
                {
                    case 1: return RedirectToAction("Index", "Admin");
                    case 2: return RedirectToAction("Index", "Ev");
                    case 3: return RedirectToAction("EvAra", "Kiraci");
                }
            }

            ViewBag.Hata = "E-posta veya şifre hatalı!";
            return View();
        }

        [HttpPost]
        public IActionResult Kayit(Kullanici k)
        {
            // Veritabanında bu e-posta adresi var mı kontrol et
            var mevcutKullanici = _repo.GetAll().FirstOrDefault(u => u.Email == k.Email);

            if (mevcutKullanici != null)
            {
                // Eğer varsa, hata mesajı hazırla ve sayfayı geri döndür
                ViewBag.Hata = "Bu e-posta adresi zaten kullanımda!";
                return View(k);
            }

            if (ModelState.IsValid)
            {
                _repo.Ekle(k);
                TempData["Mesaj"] = "Kayıt başarılı! Giriş yapabilirsiniz.";
                return RedirectToAction("Giris", "Kullanici");
            }

            return View(k);
        }
        public IActionResult Cikis()
        {
            HttpContext.Session.Clear(); 
            return RedirectToAction("Giris", "Kullanici"); 
        }
    }
}
