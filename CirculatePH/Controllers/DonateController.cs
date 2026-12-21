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
        }

        return vm;
    }
}
