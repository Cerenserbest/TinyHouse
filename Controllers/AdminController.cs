
using Microsoft.AspNetCore.Mvc;

using Microsoft.Data.SqlClient;
using System.Linq;

using TinyHouseReservation.DataAccess;
using TinyHouseReservation.Models;



namespace TinyHouseReservations.Controllers
{
    public class AdminController : Controller
    {
        private readonly AdminRepository _adminRepo;
        private readonly EvRepository _evRepo;
        private readonly RezervasyonRepository _rezervasyonRepo = new RezervasyonRepository();
        private readonly OdemeRepository _odemeRepo = new OdemeRepository();
        

        public AdminController()
        {
            _adminRepo = new AdminRepository();
            _evRepo = new EvRepository();
            _rezervasyonRepo = new RezervasyonRepository(); 
        }

        public IActionResult Dashboard()
        {
            var kullanicilar = _adminRepo.TumKullanicilariGetir();
            ViewBag.Toplam = kullanicilar.Count;
            ViewBag.Aktif = kullanicilar.Count(k => k.Durum);
            ViewBag.Pasif = kullanicilar.Count(k => !k.Durum);
            ViewBag.Admin = kullanicilar.Count(k => k.RolID == 1);

            var evRepo = new EvRepository();
            var evler = evRepo.TumEvleriGetir();
            ViewBag.ToplamEv = evler.Count;
            ViewBag.AktifEv = evler.Count(e => e.Durum);
            ViewBag.PasifEv = evler.Count(e => !e.Durum);

            var odemeRepo = new OdemeRepository();
            var odemeler = odemeRepo.TumOdemeleriGetir();
            ViewBag.ToplamOdeme = odemeler.Sum(o => o.Tutar);

            return View();
        }

        public IActionResult Ilanlar(string? durum)
        {
            var evler = _evRepo.TumEvleriGetir();

            if (!string.IsNullOrEmpty(durum))
            {
                bool durumBool = (durum == "aktif") ? true : false;
                evler = evler.Where(e => e.Durum == durumBool).ToList();
            }
            return View(evler);
        }
        public IActionResult Index()
        {
            return RedirectToAction("Dashboard");
        }

        public IActionResult KullaniciEkle()
        {
            return View("KullaniciEkle"); 
        }
        
        [HttpPost]
        public IActionResult KullaniciEkle(Kullanici yeniKullanici)
        {
            if (ModelState.IsValid)
            {
                _adminRepo.KullaniciEkle(yeniKullanici);

                
                return RedirectToAction("Index"); 
            }

            return View(yeniKullanici); 
        }
        public IActionResult KullaniciDuzenle(int id)
        {
            var kullanici = _adminRepo.KullaniciGetirById(id);
            if (kullanici == null)
            {
                return NotFound();
            }
            return View(kullanici);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult KullaniciDuzenle(Kullanici model)
        {
            if (ModelState.IsValid)
            {
                var kullaniciDb = _adminRepo.KullaniciGetirById(model.KullaniciID);
                if (kullaniciDb == null)
                {
                    return NotFound();
                }

                kullaniciDb.Ad = model.Ad;
                kullaniciDb.Soyad = model.Soyad;
                kullaniciDb.Email = model.Email;
                kullaniciDb.Sifre = model.Sifre;
                kullaniciDb.RolID = model.RolID;
                kullaniciDb.Durum = model.Durum;

                try
                {
                    _adminRepo.KullaniciGuncelle(kullaniciDb);
                    return RedirectToAction("KullanicilariListele");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Güncelleme sırasında hata oluştu: " + ex.Message);
                }
            }

            
            return View(model);
        }

        [HttpPost]
        [HttpPost]
        public IActionResult RezervasyonIptal(int id)
        {
            _rezervasyonRepo.RezervasyonIptal(id);
            return RedirectToAction("Rezervasyonlar");
        }


        public IActionResult KullaniciSil(int id)
        {
            _adminRepo.KullaniciSil(id);
            return RedirectToAction("Index");
        }

        public IActionResult KullanicilariListele(string? durum, string? rol, string? arama)
        {
            var kullanicilar = _adminRepo.TumKullanicilariGetir();

            if (!string.IsNullOrEmpty(durum))
            {
                if (durum == "aktif")
                    kullanicilar = kullanicilar.Where(k => k.Durum == true).ToList();
                else if (durum == "pasif")
                    kullanicilar = kullanicilar.Where(k => k.Durum == false).ToList();
            }

            if (!string.IsNullOrEmpty(rol) && rol == "admin")
            {
                kullanicilar = kullanicilar.Where(k => k.RolID == 1).ToList();
            }

            if (!string.IsNullOrEmpty(arama))
            {
                string aramaLower = arama.ToLower();
                kullanicilar = kullanicilar.Where(k =>
                    (k.Ad + " " + k.Soyad).ToLower().Contains(aramaLower) ||
                    k.Email.ToLower().Contains(aramaLower)
                ).ToList();
            }

            return View("KullanicilariListele", kullanicilar);
        }
        public IActionResult Rezervasyonlar(string? durum)
        {
            var rezervasyonlar = _rezervasyonRepo.TumRezervasyonlariGetir();

            if (durum == "aktif")
                rezervasyonlar = rezervasyonlar.Where(r => r.Durum == "Onaylandi").ToList();
            else if (durum == "iptal")
                rezervasyonlar = rezervasyonlar.Where(r => r.Durum == "İptal").ToList();

            return View("RezervasyonlariListele", rezervasyonlar);
        }




        public IActionResult EvleriListele(string? durum)
        {
            List<Ev> evler;

            if (!string.IsNullOrEmpty(durum))
            {
                bool durumBool = durum.ToLower() == "aktif" ? true : false;
                evler = _evRepo.EvleriDurumaGoreGetir(durumBool);
            }
            else
            {
                evler = _evRepo.TumEvleriGetir();
            }

            return View("EvleriListele", evler);
        }



        public IActionResult RezervasyonlariListele()
        {
            var rezervasyonRepo = new RezervasyonRepository();

            return View("RezervasyonlariListele", rezervasyonRepo.TumRezervasyonlariGetir());
        }
        [HttpGet]
        public IActionResult RezervasyonDetay(int id)
        {
            var rezervasyon = _rezervasyonRepo.RezervasyonGetirById(id);
            if (rezervasyon == null)
            {
                return NotFound();
            }
            return View(rezervasyon);
        }
        

        
        [HttpPost]
        public IActionResult EvDuzenle(Ev guncellenenEv)
        {
            if (!ModelState.IsValid)
            {
                
                var errors = ModelState.Values
              .SelectMany(v => v.Errors)
              .Select(e => e.ErrorMessage)
              .ToList();

                ViewBag.ModelErrors = errors;

                return View(guncellenenEv);

            }

            _evRepo.Guncelle(guncellenenEv);
            return RedirectToAction("Ilanlar");
        }
        [HttpGet]
        public IActionResult EvDuzenle(int id)
        {
            var ev = _evRepo.GetById(id);
            if (ev == null)
            {
                return NotFound();
            }
            return View(ev); 
        }
        public IActionResult EvSil(int id)
        {
            _evRepo.EvSil(id); // Artık bu metot evi pasife çekiyor
            TempData["SuccessMessage"] = "İlan başarıyla yayından kaldırıldı (Pasif yapıldı).";
            return RedirectToAction("Ilanlar");
        }
        public IActionResult Odemeler()
        {
            var odemeler = _odemeRepo.TumOdemeleriGetir();

            Console.WriteLine("🔍 TOPLAM ÖDEME: " + odemeler.Count);

            foreach (var o in odemeler)
            {
                Console.WriteLine($"🧾 ID: {o.OdemeID}, Kullanıcı: {o.KullaniciID}, Tutar: {o.Tutar}, Tarih: {o.OdemeTarihi}, Tip: {o.OdemeTipi}");
            }

            return View("Odemeler", odemeler);
        }
        public IActionResult Istatistik()
        {
            var kullanicilar = _adminRepo.TumKullanicilariGetir();
            var rezervasyonlar = _rezervasyonRepo.TumRezervasyonlariGetir();
            var odemeler = _odemeRepo.TumOdemeleriGetir();

            var model = new
            {
                ToplamKullanici = kullanicilar.Count,
                AktifKullanici = kullanicilar.Count(k => k.Durum),
                YeniKullanici = kullanicilar.Count(k => k.KayitTarihi >= DateTime.Now.AddDays(-7)),
                ToplamRezervasyon = rezervasyonlar.Count,
                BugunRezervasyon = rezervasyonlar.Count(r => r.BaslangicTarihi.Date == DateTime.Now.Date),
                ToplamOdeme = odemeler.Count,
                ToplamTutar = odemeler.Sum(o => o.Tutar)
            };

            return View("Istatistik", model);
        }
        public JsonResult AylikGrafikVerileri()
        {
            var rezervasyonlar = _adminRepo.AylikRezervasyonSayisi();
            var odemeler = _adminRepo.AylikOdemeToplami();

            var aylar = rezervasyonlar.Select(x =>
                DateTime.Parse(x.Ay + "-01").ToString("MMMM", new System.Globalization.CultureInfo("tr-TR"))
            ).ToList();

            var result = new
            {
                aylar = aylar, 
                rezervasyonSayilari = rezervasyonlar.Select(x => x.RezervasyonSayisi).ToList(),
                odemeToplamlari = odemeler.Select(x => x.Tutar).ToList()
            };

            return Json(result);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult KullaniciDurumDegistir(int id)
        {
            var kullanici = _adminRepo.KullaniciGetirById(id);
            if (kullanici != null)
            {
                kullanici.Durum = !kullanici.Durum; 
                _adminRepo.KullaniciGuncelle(kullanici);
            }
            return RedirectToAction("KullanicilariListele");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult KullaniciDurumGuncelle(int id)
        {


            var kullanici = _adminRepo.KullaniciGetirById(id);
            if (kullanici == null)
            {
                TempData["Hata"] = "Kullanıcı bulunamadı.";
                return RedirectToAction("KullanicilariListele");
            }

            kullanici.Durum = !kullanici.Durum;
            _adminRepo.KullaniciGuncelle(kullanici);

            TempData["Mesaj"] = "Kullanıcı durumu güncellendi.";
            return RedirectToAction("KullanicilariListele");
        }
    }
}
