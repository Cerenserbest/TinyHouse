using Microsoft.AspNetCore.Mvc;
using TinyHouseReservation.DataAccess;
using TinyHouseReservation.Models;

namespace TinyHouseReservation.Controllers
{
    public class BildirimController : Controller
    {
        private readonly BildirimRepository _repo = new();

        public IActionResult Index()

        {
            var kullaniciId = HttpContext.Session.GetInt32("KullaniciID");

            if (kullaniciId == null)
            {
                return RedirectToAction("Giris", "Kullanici");
            }

            var bildirimler = _repo.GetBildirimlerByKullanici(kullaniciId.Value);
            return View(bildirimler);
        }
    }
}