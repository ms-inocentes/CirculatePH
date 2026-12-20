using Microsoft.AspNetCore.Mvc;
using CirculatePH.Data;
using CirculatePH.Models;

namespace CirculatePH.Controllers;

public class ProfileController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        var donor = AppData.CurrentDonor;
        return View(new ProfileForm
        {
            FullName = donor.FullName,
            ContactNumber = donor.ContactNumber,
            BirthDate = donor.BirthDate,
            Location = donor.Location,
            BloodType = donor.BloodType
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Index(ProfileForm form)
    {
        if (form.BirthDate.HasValue && form.BirthDate.Value.Date > DateTime.Today)
            ModelState.AddModelError(nameof(form.BirthDate), "Birth date cannot be in the future.");

        if (!string.IsNullOrEmpty(form.BloodType) && !BloodTypes.All.Contains(form.BloodType))
            ModelState.AddModelError(nameof(form.BloodType), "Choose a valid blood type.");

        if (!ModelState.IsValid)
            return View(form);

        var donor = AppData.CurrentDonor;
        donor.FullName = form.FullName.Trim();
        donor.ContactNumber = form.ContactNumber.Trim();
        donor.BirthDate = form.BirthDate;
        donor.Location = form.Location?.Trim() ?? string.Empty;
        donor.BloodType = form.BloodType ?? string.Empty;

        TempData["Success"] = "Profile updated.";
        return RedirectToAction(nameof(Index));
    }
}
