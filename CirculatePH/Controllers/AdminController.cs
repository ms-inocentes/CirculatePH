using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CirculatePH.Data;
using CirculatePH.Models;

namespace CirculatePH.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _db;

    public AdminController(UserManager<ApplicationUser> userManager, AppDbContext db)
    {
        _userManager = userManager;
        _db = db;
    }

    // Placeholder dashboard: verifying blood banks and requests comes in a later phase.
    public async Task<IActionResult> Index()
    {
        var vm = new AdminDashboardViewModel
        {
            DonorCount = (await _userManager.GetUsersInRoleAsync("User")).Count,
            BloodBankCount = await _db.BloodBanks.CountAsync(),
            PendingBloodBankCount = await _db.BloodBanks.CountAsync(b => !b.IsVerified)
        };

        return View(vm);
    }
}
