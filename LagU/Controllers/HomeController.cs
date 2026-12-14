using LagU.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace LagU.Controllers
{
    public class HomeController : Controller
    {   //==================================================================================HOME======================================================================================//
        public IActionResult Index()
        {
            return View();
        }
        //==================================================================================OPEN_TODAY======================================================================================//
        public IActionResult OpenToday()
        {
            return View();
        }
        //==================================================================================ERROR======================================================================================//
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
       
        }

    }

