using Microsoft.AspNetCore.Mvc;
using SampleMVC.Models;
using System.Diagnostics;

namespace SampleMVC.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            var model =  new TestViewModel();
            return View(model);
        }

        [HttpPost]
        public IActionResult Index(TestViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Process the submitted data in 'model'
                // For demonstration, we'll just return the same view with the model
                return View(model);
            }
            // If validation fails, redisplay the form with validation messages
            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
