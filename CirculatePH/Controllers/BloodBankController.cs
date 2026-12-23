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

    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var center = await _db.BloodBanks.AsNoTracking().FirstOrDefaultAsync(b => b.OwnerUserId == user.Id);

        ViewData["IncomingRequests"] = await _db.BloodRequests.AsNoTracking()
            .Where(r => r.Status == "Active")
            .OrderByDescending(r => r.Urgency == "Emergency")
            .ThenByDescending(r => r.CreatedAt)
            .Take(50)
            .ToListAsync();

        return View(center);
    }

    [HttpGet]
    public async Task<IActionResult> RequestDetails(int id)
    {
        var request = await _db.BloodRequests.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
        if (request == null) return NotFound();

        return View(request);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RespondToRequest(int id, string decision, string? reason)
    {
        var request = await _db.BloodRequests.FindAsync(id);
        if (request == null) return NotFound();

        switch (decision)
        {
            case "accept":
                request.Status = "Matched";
                request.DeclineReason = null;
                TempData["Success"] = $"Accepted request for {request.PatientName}.";
                break;

            case "decline":
                request.Status = "Declined";
                var cleaned = reason?.Trim();
                request.DeclineReason = string.IsNullOrEmpty(cleaned)
                    ? "Declined by blood bank."
                    : (cleaned.Length > 200 ? cleaned[..200] : cleaned);
                TempData["Success"] = $"Declined request for {request.PatientName}.";
                break;

            default:
                return BadRequest();
        }

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}