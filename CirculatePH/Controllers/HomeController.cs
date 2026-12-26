using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CirculatePH.Data;
using CirculatePH.Models;

namespace CirculatePH.Controllers;

public class HomeController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _db;

    public HomeController(UserManager<ApplicationUser> userManager, AppDbContext db)
    {
        _userManager = userManager;
        _db = db;
    }

    [Authorize]
    public async Task<IActionResult> Index()
    {
        // Blood banks and admins have their own dashboards.
        if (User.IsInRole("Admin")) return RedirectToAction("Index", "Admin");
        if (User.IsInRole("BloodBank")) return RedirectToAction("Index", "BloodBank");

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var donor = user.ToDonorProfile();

        var banks = BankLocator.Rank(
            await _db.BloodBanks.AsNoTracking().Where(b => b.IsVerified).ToListAsync(),
            user.Latitude, user.Longitude);

        var vm = new HomeViewModel
        {
            Donor = donor,
            RecentRequests = await _db.BloodRequests.AsNoTracking()
                .Where(r => r.RequesterId == user.Id)
                .OrderByDescending(r => r.CreatedAt)
                .Take(3)
                .ToListAsync(),
            ActiveRequestCount = await _db.BloodRequests
                .CountAsync(r => r.RequesterId == user.Id && r.Status == "Active"),
            HasLocation = user.Latitude.HasValue && user.Longitude.HasValue
        };

        // With a saved location, show banks within 5 km (or the nearest ones if none are).
        var nearby = vm.HasLocation ? BankLocator.WithinRadius(banks) : new List<BloodBankCenter>();
        vm.NoneInRadius = vm.HasLocation && nearby.Count == 0;
        vm.Banks = (nearby.Count > 0 ? nearby : banks).Take(3).ToList();

        if (donor.HasCompletedDonorScreening)
        {
            var (isEligible, _) = donor.CheckEligibility();
            vm.EligibilityLabel = isEligible ? "Eligible to donate" : "Not eligible yet";
            vm.EligibilityClass = isEligible ? "pill-ok" : "pill-warn";
        }

        return View(vm);
    }

    [AllowAnonymous]
    public IActionResult Privacy()
    {
        return View();
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
