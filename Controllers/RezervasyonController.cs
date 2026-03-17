using Newtonsoft.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System;
using TinyHouseReservation.DataAccess;
using TinyHouseReservation.Models;


namespace TinyHouseReservations.Controllers
{

    public class RezervasyonController : Controller
    {

        private readonly DatabaseHelper _db = new DatabaseHelper();
        private readonly GelirRepository _gelirRepo = new GelirRepository();

        private readonly RezervasyonRepository _repo = new RezervasyonRepository();
        private readonly EvRepository _evRepo = new EvRepository();
        private SqlCommand cmd;

        [HttpGet]
        public IActionResult Yeni(int evID)
        {
            var ev = _evRepo.GetById(evID);
            if (ev == null) return NotFound();

            var model = new Rezervasyon
            {
                EvID = evID,
                Ev = ev,
                BaslangicTarihi = DateTime.Today,
                BitisTarihi = DateTime.Today.AddDays(1)
            };

            var rezerveTarihler = _repo.RezerveTarihler(evID);
            ViewBag.RezerveTarihlerJson = JsonConvert.SerializeObject(rezerveTarihler);

            ViewBag.EvBaslik = ev.Baslik;

            return View(model);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Yeni(Rezervasyon model)
        {
            if (model.BaslangicTarihi < DateTime.Today || model.BitisTarihi < DateTime.Today)
                ModelState.AddModelError("", "Geçmiş tarihlere rezervasyon yapılamaz.");

            if (model.BitisTarihi <= model.BaslangicTarihi)
                ModelState.AddModelError("", "Bitiş tarihi, başlangıç tarihinden sonra olmalıdır.");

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

        [HttpGet]
        public IActionResult OnayEkrani(int evId, string baslangic, string bitis)
        {
            if (!DateTime.TryParse(baslangic, out DateTime baslangicTarihi) ||
                !DateTime.TryParse(bitis, out DateTime bitisTarihi))
                return BadRequest("Tarih formatı hatalı.");

            var ev = _evRepo.GetById(evId);
            if (ev == null) return NotFound();

            var model = new Rezervasyon
            {
                EvID = evId,
                Ev = ev,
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
            if (model.BaslangicTarihi < DateTime.Today || model.BitisTarihi < DateTime.Today)
            {
                TempData["Hata"] = "Geçmiş bir tarihe rezervasyon yapılamaz.";
                return RedirectToAction("Yeni", new { evID = model.EvID });
            }

            if (model.BitisTarihi <= model.BaslangicTarihi)
            {
                TempData["Hata"] = "Bitiş tarihi, başlangıç tarihinden sonra olmalıdır.";
                return RedirectToAction("Yeni", new { evID = model.EvID });
            }

            int? kullaniciID = HttpContext.Session.GetInt32("KullaniciID");
            if (kullaniciID == null)
            {
                TempData["Hata"] = "Lütfen giriş yapınız.";
                return RedirectToAction("Giris", "Kullanici");
            }

            model.KullaniciID = kullaniciID.Value;


            var ev = _evRepo.GetById(model.EvID);
            if (ev == null)
            {
                TempData["Hata"] = "Ev bulunamadı.";
                return RedirectToAction("Yeni", new { evID = model.EvID });
            }

            int gunSayisi = (model.BitisTarihi - model.BaslangicTarihi).Days;
            if (gunSayisi == 0) gunSayisi = 1;


            model.ToplamFiyat = ev.Fiyat * gunSayisi;


            model.Durum = "Beklemede";
            model.OdemeDurumu = false;
            Console.WriteLine("Veritabanına gönderilecek toplam fiyat: " + model.ToplamFiyat);
            int yeniRezervasyonId = _repo.Ekle(model);
            TempData["Mesaj"] = $"Rezervasyon başarıyla oluşturuldu. Toplam fiyat: {model.ToplamFiyat:C}";

            return RedirectToAction("OdemeSayfasi", "Odeme", new { rezervasyonId = yeniRezervasyonId });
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

        public IActionResult Gecmis() => Rezervasyonlarim();

        public IActionResult Index()
        {
            int? evSahibiID = HttpContext.Session.GetInt32("KullaniciID");
            if (evSahibiID == null)
                return RedirectToAction("Giris", "Kullanici");

            var rezervasyonlar = _repo.GetByEvSahibiID(evSahibiID.Value);


            var aktifRezervasyonlar = rezervasyonlar
                .Where(r =>
                    r.Durum != null &&
                    (
                        r.Durum.Trim().Equals("Beklemede", StringComparison.OrdinalIgnoreCase) ||
                        r.Durum.Trim().Equals("Onaylandı", StringComparison.OrdinalIgnoreCase)
                    ))
                .ToList();

            ViewBag.Mesaj = TempData["Mesaj"];
            ViewBag.Hata = TempData["Hata"];

            return View(aktifRezervasyonlar);
        }


        [HttpGet]
        public IActionResult KabulEt(int id)
        {
            _evRepo.RezervasyonDurumGuncelle(id, "Onaylandi");
            TempData["Mesaj"] = "Rezervasyon onaylandı.";
            return RedirectToAction("EvSahibiRezervasyonlarim");
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult IptalEt(int id)
        {
            int? kullaniciId = HttpContext.Session.GetInt32("KullaniciID");
            if (kullaniciId == null)
            {
                return RedirectToAction("Giris", "Kullanici");
            }


            var rezervasyon = _repo.GetByID(id);
            if (rezervasyon == null || rezervasyon.KullaniciID != kullaniciId)
            {
                TempData["Hata"] = "Bu rezervasyonu iptal edemezsiniz.";
                return RedirectToAction("Rezervasyonlarim");
            }


            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();
                var cmd = new SqlCommand("UPDATE Rezervasyon SET Durum = 'İptal' WHERE RezervasyonID = @id", conn);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }

            TempData["Mesaj"] = "Rezervasyonunuz başarıyla iptal edildi.";
            return RedirectToAction("Rezervasyonlarim");
        }




        [HttpGet]
        public IActionResult Reddet(int id)
        {
            _evRepo.RezervasyonDurumGuncelle(id, "Iptal");
            TempData["Mesaj"] = "Rezervasyon reddedildi.";
            return RedirectToAction("EvSahibiRezervasyonlarim");
        }

        [HttpGet]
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


                var ev = _evRepo.GetById(rezervasyon.EvID);
                if (ev == null)
                {
                    TempData["Hata"] = "Ev bilgisi bulunamadı.";
                    return RedirectToAction("Rezervasyonlarim");
                }


                int gunSayisi = (rezervasyon.BitisTarihi.Date - rezervasyon.BaslangicTarihi.Date).Days + 1;
                if (gunSayisi < 1) gunSayisi = 1;


                decimal toplamTutar = ev.Fiyat * gunSayisi;


                _gelirRepo.OdemeEkle(ev.EvSahibiID, toplamTutar, DateTime.Now);


                TempData["Mesaj"] = "Ödeme başarılı, gelir güncellendi.";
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

            if (string.IsNullOrEmpty(rezervasyon.Durum))
            {
                rezervasyon.Durum = "Beklemede";
            }

            return View(rezervasyon);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Degistir(Rezervasyon model)
        {
            // Model doğrulamasına takılan yan nesneleri temizliyoruz
            ModelState.Remove("Ev");
            ModelState.Remove("Kullanici");
            ModelState.Remove("EvBaslik");
            ModelState.Remove("KiraciAdSoyad");

            if (!ModelState.IsValid)
            {
                // Eğer hala buraya giriyorsa, hangi alanın hata verdiğini Output penceresinde göreceksin
                return View(model);
            }

            try
            {
                var mevcut = _repo.GetByID(model.RezervasyonID);
                if (mevcut == null) return NotFound();

                // 1. Tarihleri Güncelle
                mevcut.BaslangicTarihi = model.BaslangicTarihi;
                mevcut.BitisTarihi = model.BitisTarihi;

                // 2. Yeni Fiyatı Hesapla (Burası kritik!)
                var ev = _evRepo.GetById(mevcut.EvID);
                int gunSayisi = (mevcut.BitisTarihi - mevcut.BaslangicTarihi).Days;
                if (gunSayisi <= 0) gunSayisi = 1;
                mevcut.ToplamFiyat = ev.Fiyat * gunSayisi;

                // 3. Veritabanına Yaz
                _repo.Update(mevcut);

                TempData["Mesaj"] = "Rezervasyon başarıyla güncellendi.";
                return RedirectToAction("Rezervasyonlarim");
            }
            catch (Exception ex)
            {
                ViewBag.Hata = "Güncelleme sırasında bir hata oluştu: " + ex.Message;
                return View(model);
            }
        }
        public IActionResult EvSahibiRezervasyonlarim()
        {
            int sahipId = HttpContext.Session.GetInt32("KullaniciID") ?? 0;
            if (sahipId == 0)
            {
                TempData["Hata"] = "Lütfen giriş yapınız.";
                return RedirectToAction("Giris", "Kullanici");
            }

            var rezervasyonlar = _evRepo.GetRezervasyonlarBySahipId(sahipId);
            return View(rezervasyonlar);
        }
        public int Ekle(Rezervasyon model)
        {
            using (SqlConnection conn = _db.GetConnection())
            {
                conn.Open();

                string sql = @"
        INSERT INTO Rezervasyon 
        (EvID, KiraciID, BaslangicTarihi, BitisTarihi, Durum, OdemeDurumu, ToplamFiyat) 
        OUTPUT INSERTED.RezervasyonID
        VALUES (@EvID, @KiraciID, @BaslangicTarihi, @BitisTarihi, @Durum, @OdemeDurumu, @ToplamFiyat)";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    model.Durum = "Beklemede";

                    cmd.Parameters.AddWithValue("@EvID", model.EvID);
                    cmd.Parameters.AddWithValue("@KiraciID", model.KullaniciID);
                    cmd.Parameters.AddWithValue("@BaslangicTarihi", model.BaslangicTarihi);
                    cmd.Parameters.AddWithValue("@BitisTarihi", model.BitisTarihi);
                    cmd.Parameters.AddWithValue("@Durum", model.Durum);
                    cmd.Parameters.AddWithValue("@OdemeDurumu", model.OdemeDurumu);
                    cmd.Parameters.AddWithValue("@ToplamFiyat", model.ToplamFiyat);

                    int yeniId = (int)cmd.ExecuteScalar();

                    return yeniId;
                }
            }
        }

    }
}