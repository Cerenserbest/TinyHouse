using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using TinyHouseKiraci.Data; 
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
        [HttpGet]
        // 'string sirala' parametresini ekledik
        public IActionResult EvAra(decimal? minFiyat, decimal? maxFiyat, string konum, string sirala)
        {
            // Repository'deki yeni metodunu çağırıyoruz (sirala bilgisini göndererek)
            List<Ev> evler = _repository.EvleriGetir(minFiyat, maxFiyat, konum, sirala);

            // Filtre değerlerini View'da tekrar inputlara basabilmek için ViewBag'e atıyoruz
            ViewBag.MinFiyat = minFiyat;
            ViewBag.MaxFiyat = maxFiyat;
            ViewBag.Konum = konum;
            ViewBag.Sirala = sirala;

            return View(evler);
        }

        public IActionResult Index()
        {
            return RedirectToAction("AnaSayfa");
        }

        public IActionResult AnaSayfa()
        {
            string kullaniciAdi = User.Identity.Name ?? "Misafir";

            
            List<RezervasyonDetay> sonRezervasyonlar = new List<RezervasyonDetay>(); 
            var toplamRezervasyonSayisi = 0; 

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


