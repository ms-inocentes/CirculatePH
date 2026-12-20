using Microsoft.AspNetCore.Mvc;
using CirculatePH.Data;
using CirculatePH.Models;

namespace CirculatePH.Controllers;

public class RequestsController : Controller
{
    public IActionResult Index()
    {
        var requests = AppData.Requests.OrderByDescending(r => r.CreatedAt).ToList();
        return View(requests);
    }

    [HttpGet]
    public IActionResult Create()
    {
        var donor = AppData.CurrentDonor;
        return View(new NewRequestForm
        {
            PatientName = donor.FullName,
            BirthDate = donor.BirthDate,
            BloodType = donor.BloodType,
            Location = donor.Location,
            ContactNumber = donor.ContactNumber
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(NewRequestForm form)
    {
        if (form.BirthDate.HasValue && form.BirthDate.Value.Date > DateTime.Today)
            ModelState.AddModelError(nameof(form.BirthDate), "Birth date cannot be in the future.");

        if (!string.IsNullOrEmpty(form.BloodType) && !BloodTypes.All.Contains(form.BloodType))
            ModelState.AddModelError(nameof(form.BloodType), "Choose a valid blood type.");

        if (!ModelState.IsValid)
            return View(form);

        var request = new BloodRequest
        {
            Id = AppData.NextRequestId(),
            PatientName = form.PatientName.Trim(),
            BirthDate = form.BirthDate,
            BloodType = form.BloodType,
            UnitsNeeded = form.UnitsNeeded ?? 1,
            Location = form.Location.Trim(),
            RequestFor = form.RequestFor,
            Urgency = form.Urgency,
            ContactNumber = form.ContactNumber.Trim(),
            Status = "Active",
            VerificationTag = "Pending",
            AlertedBanksCount = AppData.BloodBanks.Count(b => b.IsVerified),
            CreatedAt = DateTime.Now
        };

        AppData.Requests.Add(request);
        TempData["Success"] = "Your request was sent to nearby verified blood banks.";
        return RedirectToAction(nameof(Index));
    }
}
