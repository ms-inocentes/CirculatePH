using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CirculatePH.Data;
using CirculatePH.Models;

namespace CirculatePH.Controllers;

[Authorize(Roles = "User")]
public class RequestsController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _db;

    public RequestsController(UserManager<ApplicationUser> userManager, AppDbContext db)
    {
        _userManager = userManager;
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var requests = await _db.BloodRequests.AsNoTracking()
            .Where(r => r.RequesterId == user.Id)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        return View(requests);
    }

    // The user's own details, which the form fills in when "For Myself" is chosen.
    // "For Someone Else" clears them, so another person's request starts blank.
    private void SetMyDetails(ApplicationUser user)
    {
        ViewData["MyName"] = user.FullName;
        ViewData["MyBirth"] = user.BirthDate?.ToString("yyyy-MM-dd") ?? string.Empty;
        ViewData["MyBlood"] = user.BloodType;
        ViewData["MyLocation"] = user.Location;
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        SetMyDetails(user);

        return View(new NewRequestForm
        {
            PatientName = user.FullName,
            BirthDate = user.BirthDate,
            BloodType = user.BloodType,
            Location = user.Location,
            ContactNumber = user.ContactNumber
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(NewRequestForm form)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        if (form.BirthDate.HasValue && form.BirthDate.Value.Date > DateTime.Today)
            ModelState.AddModelError(nameof(form.BirthDate), "Birth date cannot be in the future.");

        if (!string.IsNullOrEmpty(form.BloodType) && !BloodTypes.All.Contains(form.BloodType))
            ModelState.AddModelError(nameof(form.BloodType), "Choose a valid blood type.");

        if (form.Urgency == "Scheduled" && !form.NeededBy.HasValue)
            ModelState.AddModelError(nameof(form.NeededBy), "Choose the date you need the blood by.");

        if (form.NeededBy.HasValue && form.NeededBy.Value.Date < DateTime.Today)
            ModelState.AddModelError(nameof(form.NeededBy), "The date can't be in the past.");

        if (!ModelState.IsValid)
        {
            SetMyDetails(user);
            return View(form);
        }

        var request = new BloodRequest
        {
            RequesterId = user.Id,
            PatientName = form.PatientName.Trim(),
            BirthDate = form.BirthDate,
            BloodType = form.BloodType,
            UnitsNeeded = form.UnitsNeeded ?? 1,
            Location = form.Location.Trim(),
            RequestFor = form.RequestFor,
            Urgency = form.Urgency,
            NeededBy = form.NeededBy?.Date ?? (form.Urgency == "Emergency" ? DateTime.Today : DateTime.Today.AddDays(1)),
            ContactNumber = form.ContactNumber.Trim(),
            Status = "Active",
            VerificationTag = "Pending",
            AlertedBanksCount = await _db.BloodBanks.CountAsync(b => b.IsVerified),
            CreatedAt = DateTime.Now
        };

        _db.BloodRequests.Add(request);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Your request was sent to nearby verified blood banks.";
        return RedirectToAction(nameof(Index));
    }
}
