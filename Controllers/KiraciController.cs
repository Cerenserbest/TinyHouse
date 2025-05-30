using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using TinyHouseKiraci.Data; // Repository ve Ev modeli için namespace
using Microsoft.Extensions.Configuration;
using TinyHouseReservation.Models;

namespace TinyHouseKiraci.Controllers
{
    public class KiraciController : Controller
    {
        private readonly KiraciRepository _repository;

        public KiraciController(IConfiguration configuration)
        {
            string connectionString = configuration.GetConnectionString("TinyHouseDb");
            _repository = new KiraciRepository(connectionString);
        }

        [HttpGet]
        public IActionResult EvAra(decimal? minFiyat, decimal? maxFiyat, string konum)
        {
            List<Ev> evler = _repository.EvleriGetir(minFiyat, maxFiyat, konum);
            return View(evler);
        }

        public IActionResult Index()
        {
            // /Kiraci çağrıldığında AnaSayfa action'ına yönlendir
            return RedirectToAction("AnaSayfa");
        }

        public IActionResult AnaSayfa()
        {
            string kullaniciAdi = User.Identity.Name ?? "Misafir";

            // Burada boş liste ve 0 döndürülüyor, böylece NotImplementedException alınmaz
            List<RezervasyonDetay> sonRezervasyonlar = new List<RezervasyonDetay>(); // boş liste
            var toplamRezervasyonSayisi = 0; // sıfır

            var model = new KiraciAnaSayfaViewModel
            {
                KullaniciAdi = kullaniciAdi,
                SonRezervasyonlar = sonRezervasyonlar,
                ToplamRezervasyonSayisi = toplamRezervasyonSayisi
            };

            return View(model);
        }
    }
}


