using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using CirculatePH.Data;
using CirculatePH.Models;

namespace CirculatePH.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        var donor = AppData.CurrentDonor;

        var vm = new HomeViewModel
        {
            Donor = donor,
            RecentRequests = AppData.Requests.OrderByDescending(r => r.CreatedAt).Take(3).ToList(),
            ActiveRequestCount = AppData.Requests.Count(r => r.Status == "Active"),
            Banks = AppData.BloodBanks.OrderBy(b => b.DistanceFromUserKm).Take(3).ToList()
        };

        if (donor.HasCompletedDonorScreening)
        {
            var (isEligible, _) = donor.CheckEligibility();
            vm.EligibilityLabel = isEligible ? "Eligible to donate" : "Not eligible yet";
            vm.EligibilityClass = isEligible ? "pill-ok" : "pill-warn";
        }

        return View(vm);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    // There is no authentication yet, so logging out just returns to the home page.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        return RedirectToAction(nameof(Index));
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
