using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CirculatePH.Data;
using CirculatePH.Models;

namespace CirculatePH.Controllers;

[Authorize(Roles = "BloodBank")]
public class BloodBankController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _db;

    public BloodBankController(UserManager<ApplicationUser> userManager, AppDbContext db)
    {
        _userManager = userManager;
        _db = db;
    }

    // Placeholder dashboard: stock management and incoming requests come in the next phase.
    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var center = await _db.BloodBanks.AsNoTracking().FirstOrDefaultAsync(b => b.OwnerUserId == user.Id);
        return View(center);
    }
}
