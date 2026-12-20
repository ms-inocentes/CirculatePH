using Microsoft.AspNetCore.Mvc;
using CirculatePH.Data;
using CirculatePH.Models;

namespace CirculatePH.Controllers;

public class DonateController : Controller
{
    // First visit shows the screening form; after that it shows the result.
    // ?edit=true lets the donor change their answers.
    [HttpGet]
    public IActionResult Index(bool edit = false)
    {
        var donor = AppData.CurrentDonor;
        var form = new DonorScreeningForm
        {
            WeightKg = donor.WeightKg,
            LastDonationDate = donor.LastDonationDate,
            HasRecentTattooOrPiercing = donor.HasRecentTattooOrPiercing,
            HasRecentIllness = donor.HasRecentIllness,
            IsAnonymous = donor.IsAnonymous,
            MedicalNotes = donor.MedicalNotes
        };

        return View(BuildViewModel(form, showForm: edit || !donor.HasCompletedDonorScreening));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Index([Bind(Prefix = "Form")] DonorScreeningForm form)
    {
        // Fields are rendered as "Form.<Property>" because the view model wraps the form.
        if (form.LastDonationDate.HasValue && form.LastDonationDate.Value.Date > DateTime.Today)
            ModelState.AddModelError("Form.LastDonationDate", "Last donation date cannot be in the future.");

        if (!ModelState.IsValid)
            return View(BuildViewModel(form, showForm: true));

        var donor = AppData.CurrentDonor;
        donor.WeightKg = form.WeightKg;
        donor.LastDonationDate = form.LastDonationDate;
        donor.HasRecentTattooOrPiercing = form.HasRecentTattooOrPiercing;
        donor.HasRecentIllness = form.HasRecentIllness;
        donor.IsAnonymous = form.IsAnonymous;
        donor.MedicalNotes = form.MedicalNotes?.Trim() ?? string.Empty;
        donor.HasCompletedDonorScreening = true;

        return RedirectToAction(nameof(Index));
    }

    private DonateViewModel BuildViewModel(DonorScreeningForm form, bool showForm)
    {
        var donor = AppData.CurrentDonor;
        var vm = new DonateViewModel
        {
            Donor = donor,
            Form = form,
            ShowForm = showForm,
            Banks = AppData.BloodBanks.OrderBy(b => b.DistanceFromUserKm).ToList()
        };

        if (donor.HasCompletedDonorScreening)
        {
            var (isEligible, reasons) = donor.CheckEligibility();
            vm.IsEligible = isEligible;
            vm.Reasons = reasons;
        }

        return vm;
    }
}
