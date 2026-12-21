using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CirculatePH.Data;
using CirculatePH.Models;

namespace CirculatePH.Controllers;

[Authorize(Roles = "User")]
public class ProfileController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _db;

    public ProfileController(UserManager<ApplicationUser> userManager, AppDbContext db)
    {
        _userManager = userManager;
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var form = new ProfileForm
        {
            FullName = user.FullName,
            ContactNumber = user.ContactNumber,
            BirthDate = user.BirthDate,
            Location = user.Location,
            BloodType = user.BloodType
        };

        return View(await BuildViewModelAsync(user, form));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index([Bind(Prefix = "Form")] ProfileForm form)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        if (form.BirthDate.HasValue && form.BirthDate.Value.Date > DateTime.Today)
            ModelState.AddModelError("Form.BirthDate", "Birth date cannot be in the future.");

        if (!string.IsNullOrEmpty(form.BloodType) && !BloodTypes.All.Contains(form.BloodType))
            ModelState.AddModelError("Form.BloodType", "Choose a valid blood type.");

        if (!ModelState.IsValid)
            return View(await BuildViewModelAsync(user, form));

        user.FullName = form.FullName.Trim();
        user.ContactNumber = form.ContactNumber.Trim();
        user.BirthDate = form.BirthDate;
        user.Location = form.Location?.Trim() ?? string.Empty;
        user.BloodType = form.BloodType ?? string.Empty;

        await _userManager.UpdateAsync(user);

        TempData["Success"] = "Profile updated.";
        return RedirectToAction(nameof(Index));
    }

    // Called by the "Use my location" button (see _LocationPrompt.cshtml), which fills in
    // the coordinates from the browser's location prompt and submits this form.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveLocation(string? latitude, string? longitude, string? returnUrl = null)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        // Coordinates arrive as text with a "." decimal point, whatever the server's culture is.
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        var style = System.Globalization.NumberStyles.Float;
        var okLat = double.TryParse(latitude, style, culture, out var lat);
        var okLng = double.TryParse(longitude, style, culture, out var lng);

        if (!okLat || !okLng || lat < -90 || lat > 90 || lng < -180 || lng > 180)
        {
            TempData["LocationError"] = "We couldn't read your location. Please try again.";
        }
        else
        {
            user.Latitude = lat;
            user.Longitude = lng;
            user.LocationUpdatedAt = DateTime.UtcNow;
            await _userManager.UpdateAsync(user);
            TempData["Success"] = "Location saved. Showing blood banks within 5 km.";
        }

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        return RedirectToAction("Index", "Home");
    }

    private async Task<ProfilePageViewModel> BuildViewModelAsync(ApplicationUser user, ProfileForm form)
    {
        return new ProfilePageViewModel
        {
            Form = form,
            EmailAddress = user.Email ?? string.Empty,
            Age = user.ToDonorProfile().Age,
            HasLocation = user.Latitude.HasValue && user.Longitude.HasValue,
            History = await _db.DonationHistory.AsNoTracking()
                .Where(h => h.UserId == user.Id)
                .OrderByDescending(h => h.Date)
                .ToListAsync()
        };
    }
}
