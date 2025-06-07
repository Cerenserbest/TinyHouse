using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System;
using TinyHouseReservation.DataAccess;
using TinyHouseReservation.DataAccess;
using TinyHouseReservation.Models;


namespace TinyHouseReservations.Controllers
{
    public class RezervasyonController : Controller
    {
        private readonly RezervasyonRepository _repo = new RezervasyonRepository();
        private readonly EvRepository _evRepo = new EvRepository();
        private SqlCommand cmd;

        [HttpGet]
        public IActionResult Yeni(int evID)
        {
            var ev = _evRepo.GetById(evID);
            if (ev == null)
                return NotFound();

            var model = new Rezervasyon
            {
                EvID = evID,
                BaslangicTarihi = DateTime.Today,
                BitisTarihi = DateTime.Today.AddDays(1)
            };

            ViewBag.EvBaslik = ev.Baslik;
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Yeni(Rezervasyon model)
        {
            if (!ModelState.IsValid)
            {
                var ev = _evRepo.GetById(model.EvID);
                ViewBag.EvBaslik = ev?.Baslik;
                return View(model);
            }

            int? kullaniciID = HttpContext.Session.GetInt32("KullaniciID");
            if (kullaniciID == null)
            {
                TempData["Hata"] = "Lütfen önce giriş yapınız.";
                return RedirectToAction("Giris", "Kullanici");
            }

            return RedirectToAction("OnayEkrani", new
            {
                evId = model.EvID,
                baslangic = model.BaslangicTarihi.ToString("o"),
                bitis = model.BitisTarihi.ToString("o")
            });
        }

        public IActionResult Rezervasyonlarim()
        {
            int? kullaniciID = HttpContext.Session.GetInt32("KullaniciID");
            if (kullaniciID == null)
                return RedirectToAction("Giris", "Kullanici");

            var rezervasyonlar = _repo.GetByKullaniciID(kullaniciID.Value);

            ViewBag.Mesaj = TempData["Mesaj"];
            ViewBag.Hata = TempData["Hata"];

            return View("Rezervasyonlarim", rezervasyonlar);
        }

        public IActionResult Gecmis()
        {
            return Rezervasyonlarim();
        }

        public IActionResult Index()
        {
            int? evSahibiID = HttpContext.Session.GetInt32("KullaniciID");
            if (evSahibiID == null)
                return RedirectToAction("Giris", "Kullanici");

            var rezervasyonlar = _repo.GetByEvSahibiID(evSahibiID.Value);

            ViewBag.Mesaj = TempData["Mesaj"];
            ViewBag.Hata = TempData["Hata"];

            return View(rezervasyonlar);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Onayla(int id)
        {
            try
            {
                _repo.DurumGuncelle(id, "Onaylandi");
                TempData["Mesaj"] = "Rezervasyon başarıyla onaylandı.";
            }
            catch (Exception ex)
            {
                TempData["Hata"] = $"Rezervasyon onaylanırken hata oluştu: {ex.Message}";
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Reddet(int id)
        {
            try
            {
                _repo.DurumGuncelle(id, "Iptal");
                TempData["Mesaj"] = "Rezervasyon başarıyla iptal edildi.";
            }
            catch (Exception ex)
            {
                TempData["Hata"] = $"Rezervasyon iptal edilirken hata oluştu: {ex.Message}";
            }

            return RedirectToAction("Rezervasyonlarim");
        }

        public IActionResult Detay(int id)
        {
            var detay = _repo.GetDetayByID(id, cmd);
            if (detay == null)
            {
                TempData["Hata"] = "Rezervasyon bulunamadı.";
                return RedirectToAction("Rezervasyonlarim");
            }

            return View(detay);
        }

        [HttpGet]
        public IActionResult OnayEkrani(int evId, string baslangic, string bitis)
        {
            if (!DateTime.TryParse(baslangic, out DateTime baslangicTarihi) ||
                !DateTime.TryParse(bitis, out DateTime bitisTarihi))
            {
                return BadRequest("Tarih formatı hatalı.");
            }

            var ev = _evRepo.GetById(evId);
            if (ev == null)
                return NotFound();

            Rezervasyon model = new Rezervasyon
            {
                EvID = evId,
                BaslangicTarihi = baslangicTarihi,
                BitisTarihi = bitisTarihi,
                EvBaslik = ev.Baslik
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult OnaylaRezervasyon(Rezervasyon model)
        {
            int? kullaniciID = HttpContext.Session.GetInt32("KullaniciID");
            if (kullaniciID == null)
            {
                TempData["Hata"] = "Lütfen giriş yapınız.";
                return RedirectToAction("Giris", "Kullanici");
            }

            model.KullaniciID = kullaniciID.Value;
            model.Durum = "Beklemede";
            model.OdemeDurumu = false;

            int yeniRezervasyonId = _repo.Ekle(model);

            TempData["Mesaj"] = "Rezervasyon başarıyla oluşturuldu.";

            return RedirectToAction("OdemeSayfasi", "Odeme", new { rezervasyonId = yeniRezervasyonId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult OdemeTamamla(int rezervasyonId)
        {
            int? kullaniciID = HttpContext.Session.GetInt32("KullaniciID");
            if (kullaniciID == null)
            {
                TempData["Hata"] = "Lütfen giriş yapınız.";
                return RedirectToAction("Giris", "Kullanici");
            }

            var rezervasyon = _repo.GetById(rezervasyonId);
            if (rezervasyon == null || rezervasyon.KullaniciID != kullaniciID.Value)
            {
                TempData["Hata"] = "Rezervasyon bulunamadı veya yetkisiz erişim.";
                return RedirectToAction("Rezervasyonlarim");
            }

            rezervasyon.OdemeDurumu = true;

            try
            {
                _repo.Update(rezervasyon);
                TempData["Mesaj"] = "Ödeme başarılı, rezervasyon güncellendi.";
            }
            catch (Exception ex)
            {
                TempData["Hata"] = $"Ödeme güncellenirken hata oluştu: {ex.Message}";
            }

            return RedirectToAction("Rezervasyonlarim");
        }

        [HttpGet]
        public IActionResult Degistir(int id)
        {
            var rezervasyon = _repo.GetById(id);
            int? kullaniciID = HttpContext.Session.GetInt32("KullaniciID");
            if (rezervasyon == null || kullaniciID == null || rezervasyon.KullaniciID != kullaniciID.Value)
            {
                TempData["Hata"] = "Rezervasyon bulunamadı veya yetkisiz erişim.";
                return RedirectToAction("Rezervasyonlarim");
            }

            return View(rezervasyon);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Degistir(Rezervasyon model)
        {
            int? kullaniciID = HttpContext.Session.GetInt32("KullaniciID");
            if (kullaniciID == null || model.KullaniciID != kullaniciID.Value)
            {
                TempData["Hata"] = "Yetkisiz erişim.";
                return RedirectToAction("Rezervasyonlarim");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var mevcut = _repo.GetById(model.RezervasyonID);

                if (mevcut == null || mevcut.KullaniciID != kullaniciID.Value)
                {
                    TempData["Hata"] = "Rezervasyon bulunamadı veya size ait değil.";
                    return RedirectToAction("Rezervasyonlarim");
                }

                mevcut.BaslangicTarihi = model.BaslangicTarihi;
                mevcut.BitisTarihi = model.BitisTarihi;

                _repo.Update(mevcut);
                TempData["Mesaj"] = "Rezervasyon başarıyla güncellendi.";
                return RedirectToAction("Rezervasyonlarim");
            }
            catch (Exception ex)
            {
                TempData["Hata"] = $"Güncelleme sırasında hata oluştu: {ex.Message}";
                return View(model);
            }
        }

    }
}







