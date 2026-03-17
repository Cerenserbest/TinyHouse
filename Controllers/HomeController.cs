using Microsoft.AspNetCore.Mvc;
using TinyHouseReservation.DataAccess;  
using TinyHouseReservation.Models;     

namespace TinyHouseReservation.Controllers
{
    public class HomeController : Controller
    {
        private readonly KullaniciRepository _repo;

        public HomeController()
        {
            _repo = new KullaniciRepository(); 
        }

        public IActionResult Index()
        {
            
            var kullanicilar = _repo.GetAll();
            return View(kullanicilar); 
        }

        
        public IActionResult Login()
        {
            return View();
        }

       
        [HttpPost]
        public IActionResult Login(string email, string sifre)
        {
            
            var kullanici = _repo.GirisYap(email, sifre);

            if (kullanici != null)
            {
               
                HttpContext.Session.SetInt32("KullaniciID", kullanici.KullaniciID);
                return RedirectToAction("Index");
            }

            
            ViewBag.Hata = "Geçersiz e-posta veya şifre.";
            return View();
        }
    }
}