using Microsoft.AspNetCore.Mvc;
using TinyHouseReservation.DataAccess;
using TinyHouseReservation.Models;

namespace TinyHouseReservation.Controllers
{
    public class EvController : Controller
    {
        private readonly RezervasyonRepository _rezervasyonRepo = new RezervasyonRepository();
        private readonly EvRepository _repo = new EvRepository();

        [HttpGet]
        public IActionResult Ekle()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Ekle(Ev ev, IFormFile? GorselDosya)
        {
            int? evSahibiID = HttpContext.Session.GetInt32("KullaniciID");
            if (evSahibiID == null)
                return RedirectToAction("Giris", "Kullanici");

            if (GorselDosya != null && GorselDosya.Length > 0)
            {
                var dosyaAdi = Path.GetFileName(GorselDosya.FileName);
                var uploadKlasoru = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads");

                if (!Directory.Exists(uploadKlasoru))
                    Directory.CreateDirectory(uploadKlasoru);

                var tamYol = Path.Combine(uploadKlasoru, dosyaAdi);
                using (var stream = new FileStream(tamYol, FileMode.Create))
                {
                    GorselDosya.CopyTo(stream);
                }

                ev.GorselYolu = "/uploads/" + dosyaAdi;
            }

            ev.EvSahibiID = evSahibiID.Value;
            _repo.Ekle(ev);
            return RedirectToAction("Index");
        }

        public IActionResult Index()
        {
            int? evSahibiID = HttpContext.Session.GetInt32("KullaniciID");
            if (evSahibiID == null)
                return RedirectToAction("Giris", "Kullanici");

            var dashboard = _repo.GetDashboard(evSahibiID.Value);
            return View(dashboard);
        }

        public IActionResult Listele()
        {
            int? evSahibiID = HttpContext.Session.GetInt32("KullaniciID");
            if (evSahibiID == null)
                return RedirectToAction("Giris", "Kullanici");

            var evler = _repo.GetEvlerByEvSahibiID(evSahibiID.Value);
            return View(evler);
        }

        [HttpGet]
        public IActionResult Duzenle(int id)
        {
            var ev = _repo.GetById(id);
            if (ev == null || ev.EvSahibiID != HttpContext.Session.GetInt32("KullaniciID"))
            {
                return RedirectToAction("Listele");
            }

            return View(ev);
        }

        [HttpPost]
        public IActionResult Duzenle(Ev ev, IFormFile? ResimDosyasi) // Isim ResimDosyasi olarak güncellendi
        {
            // 1. Mevcut evin bilgilerini çek (Eski resim yolunu korumak için)
            var mevcutEv = _repo.GetById(ev.EvID);
            if (mevcutEv == null) return NotFound();

            // 2. Yeni resim yüklendiyse işle
            if (ResimDosyasi != null && ResimDosyasi.Length > 0)
            {
                var dosyaAdi = Guid.NewGuid().ToString() + Path.GetExtension(ResimDosyasi.FileName); // Isim çakışmasını önlemek için Guid
                var uploadKlasoru = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads");

                if (!Directory.Exists(uploadKlasoru))
                    Directory.CreateDirectory(uploadKlasoru);

                var tamYol = Path.Combine(uploadKlasoru, dosyaAdi);
                using (var stream = new FileStream(tamYol, FileMode.Create))
                {
                    ResimDosyasi.CopyTo(stream);
                }

                // Yeni resim yolunu ata
                ev.GorselYolu = "/uploads/" + dosyaAdi;
            }
            else
            {
                // Yeni resim seçilmediyse eski resim yolunu koru
                ev.GorselYolu = mevcutEv.GorselYolu;
            }

            // 3. Güncelleme işlemini yap
            // Ev sahibi ID'sini session'dan tekrar doğrula (Güvenlik için)
            ev.EvSahibiID = HttpContext.Session.GetInt32("KullaniciID") ?? mevcutEv.EvSahibiID;

            _repo.Guncelle(ev);

            TempData["Mesaj"] = "İlan başarıyla güncellendi.";
            return RedirectToAction("Listele");
        }

        public IActionResult DurumDegistir(int id, bool aktifMi)
        {
            _repo.DurumGuncelle(id, aktifMi);
            return RedirectToAction("Listele");
        }

        public IActionResult Sil(int id)
        {
            bool silindi = _repo.EvSil(id);

            if (!silindi)
            {
                TempData["SilmeHatasi"] = "Bu evin rezervasyon kaydı olduğu için ilanı silemezsiniz!";
            }

            return RedirectToAction("Listele");
        }

        [HttpGet]
        public IActionResult Detay(int id)
        {
            var ev = _repo.GetById(id);
            if (ev == null)
            {
                TempData["Hata"] = "Ev bulunamadı.";
                return RedirectToAction("Index", "Home");
            }

            if (ev.EvID <= 0)
            {
                TempData["Hata"] = "Ev ID geçersiz.";
                return RedirectToAction("Index", "Home");
            }

            return View(ev);
        }

        public IActionResult Yorumlar()
        {
            int? evSahibiId = HttpContext.Session.GetInt32("KullaniciID");
            if (evSahibiId == null)
                return RedirectToAction("Giris", "Kullanici");

            var yorumRepo = new YorumRepository();
            var evRepo = new EvRepository();
            var evler = evRepo.GetByEvSahibiId(evSahibiId.Value);

            var yorumlar = new List<Yorum>();
            foreach (var ev in evler)
            {
                yorumlar.AddRange(yorumRepo.GetByEvId(ev.EvID));
            }

            return View(yorumlar);
        }

        public IActionResult Rezervasyonlar(int id)
        {
            var rezervasyonlar = _rezervasyonRepo.GetByEvID(id);
            return View("EvRezervasyonlari", rezervasyonlar);
        }

        [HttpGet]
        public IActionResult KabulEt(int id)
        {
            _rezervasyonRepo.DurumGuncelle(id, "Onaylandı");
            TempData["Mesaj"] = "Rezervasyon onaylandı.";
            return RedirectToAction("EvSahibiRezervasyonlarim");
        }

        [HttpGet]
        public IActionResult Reddet(int id)
        {
            _rezervasyonRepo.DurumGuncelle(id, "Iptal");
            TempData["Mesaj"] = "Rezervasyon reddedildi.";
            return RedirectToAction("EvSahibiRezervasyonlarim");
        }

        public IActionResult PopulerEvler()
        {
            var populerEvler = _repo.GetPopulerEvler();
            return View(populerEvler);
        }
    }
}