using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CirculatePH.Data;
using CirculatePH.Models;

namespace CirculatePH.Controllers;

[Authorize(Roles = "User")]
public class DonateController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _db;

    public DonateController(UserManager<ApplicationUser> userManager, AppDbContext db)
    {
        _userManager = userManager;
        _db = db;
    }

    // First visit shows the screening form; after that it shows the result.
    // ?edit=true lets the donor change their answers.
    [HttpGet]
    public async Task<IActionResult> Index(bool edit = false)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var form = new DonorScreeningForm
        {
            WeightKg = user.WeightKg,
            LastDonationDate = user.LastDonationDate,
            HasRecentTattooOrPiercing = user.HasRecentTattooOrPiercing,
            HasRecentIllness = user.HasRecentIllness,
            IsAnonymous = user.IsAnonymous,
            MedicalNotes = user.MedicalNotes
        };

        return View(await BuildViewModelAsync(user, form, showForm: edit || !user.HasCompletedDonorScreening));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index([Bind(Prefix = "Form")] DonorScreeningForm form)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        // Fields are rendered as "Form.<Property>" because the view model wraps the form.
        if (form.LastDonationDate.HasValue && form.LastDonationDate.Value.Date > DateTime.Today)
            ModelState.AddModelError("Form.LastDonationDate", "Last donation date cannot be in the future.");

        if (!ModelState.IsValid)
            return View(await BuildViewModelAsync(user, form, showForm: true));

        user.WeightKg = form.WeightKg;
        user.LastDonationDate = form.LastDonationDate;
        user.HasRecentTattooOrPiercing = form.HasRecentTattooOrPiercing;
        user.HasRecentIllness = form.HasRecentIllness;
        user.IsAnonymous = form.IsAnonymous;
        user.MedicalNotes = form.MedicalNotes?.Trim() ?? string.Empty;
        user.HasCompletedDonorScreening = true;

        await _userManager.UpdateAsync(user);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Bank(int id)
    {
        var bank = await _db.BloodBanks.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id && b.IsVerified);
        if (bank == null) return NotFound();
        return View(bank);
    }

    private async Task<DonateViewModel> BuildViewModelAsync(ApplicationUser user, DonorScreeningForm form, bool showForm)
    {
        var donor = user.ToDonorProfile();
        var banks = BankLocator.Rank(
            await _db.BloodBanks.AsNoTracking().Where(b => b.IsVerified).ToListAsync(),
            user.Latitude, user.Longitude);

        var hasLocation = user.Latitude.HasValue && user.Longitude.HasValue;
        var nearby = hasLocation ? BankLocator.WithinRadius(banks) : new List<BloodBankCenter>();

        var vm = new DonateViewModel
        {
            Donor = donor,
            Form = form,
            ShowForm = showForm,
            HasLocation = hasLocation,
            NoneInRadius = hasLocation && nearby.Count == 0,
            Banks = nearby.Count > 0 ? nearby : banks
        };

        if (donor.HasCompletedDonorScreening)
        {
            var (isEligible, reasons) = donor.CheckEligibility();
            vm.IsEligible = isEligible;
            vm.Reasons = reasons;

            int? age = donor.BirthDate.HasValue
                ? DateTime.Today.Year - donor.BirthDate.Value.Year -
                  (donor.BirthDate.Value.Date > DateTime.Today.AddYears(-(DateTime.Today.Year - donor.BirthDate.Value.Year)) ? 1 : 0)
                : null;

            bool ageMet = age.HasValue && age.Value >= 16 && age.Value <= 65;
            bool weightMet = donor.WeightKg.HasValue && donor.WeightKg.Value >= 50;
            bool intervalMet = !donor.LastDonationDate.HasValue || (DateTime.Today - donor.LastDonationDate.Value.Date).TotalDays >= 90;

            vm.Checks = new List<EligibilityCheck>
            {
                new EligibilityCheck
                {
                    Label = "Age 16 to 65",
                    Met = ageMet,
                    Detail = age.HasValue ? $"Your age on record: {age.Value} years old." : "Add your birth date in your profile."
                },
                new EligibilityCheck
                {
                    Label = "Weight at least 50 kg",
                    Met = weightMet,
                    Detail = donor.WeightKg.HasValue ? $"Your weight on record: {donor.WeightKg.Value:0.#} kg." : "No weight recorded."
                },
                new EligibilityCheck
                {
                    Label = "Last donation was 3+ months ago",
                    Met = intervalMet,
                    Detail = !donor.LastDonationDate.HasValue
                        ? "No previous donation on record."
                        : $"Last donation: {donor.LastDonationDate.Value:MMM d, yyyy}."
                },
                new EligibilityCheck
                {
                    Label = "No tattoo, piercing, or acupuncture in the last year",
                    Met = !donor.HasRecentTattooOrPiercing,
                    Detail = donor.HasRecentTattooOrPiercing ? "Reported within the last 12 months." : "None reported."
                },
                new EligibilityCheck
                {
                    Label = "No recent cold, flu, fever, or infection",
                    Met = !donor.HasRecentIllness,
                    Detail = donor.HasRecentIllness ? "Recent illness reported." : "None reported."
                }
            };
        }

        return vm;
    }
}