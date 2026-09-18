using Microsoft.AspNetCore.Mvc;
using SampleMVC.Models;
using System.Diagnostics;

namespace SampleMVC.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index() => View(new TestViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(TestViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            model.Saved = true;
            return View(model);
        }

        public IActionResult Privacy() => View();

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error() =>
            View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
