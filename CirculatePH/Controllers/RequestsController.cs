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
    private readonly IWebHostEnvironment _env;

    public RequestsController(UserManager<ApplicationUser> userManager, AppDbContext db, IWebHostEnvironment env)
    {
        _userManager = userManager;
        _db = db;
        _env = env;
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

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var request = await _db.BloodRequests.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id && r.RequesterId == user.Id);
        if (request == null) return NotFound();

        return View(request);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var request = await _db.BloodRequests
            .FirstOrDefaultAsync(r => r.Id == id && r.RequesterId == user.Id);
        if (request == null) return NotFound();

        _db.BloodRequests.Remove(request);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Request deleted.";
        return RedirectToAction(nameof(Index));
    }

    private void SetMyDetails(ApplicationUser? user)
    {
        ViewData["MyName"] = user?.FullName ?? string.Empty;
        ViewData["MyBirth"] = user?.BirthDate?.ToString("yyyy-MM-dd") ?? string.Empty;
        ViewData["MyBlood"] = user?.BloodType ?? string.Empty;
        ViewData["MyLocation"] = user?.Location ?? string.Empty;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Create(string? urgency = null)
    {
        var user = User.Identity?.IsAuthenticated == true ? await _userManager.GetUserAsync(User) : null;
        SetMyDetails(user);

        return View(new NewRequestForm
        {
            PatientName = user?.FullName ?? string.Empty,
            BirthDate = user?.BirthDate,
            BloodType = user?.BloodType ?? string.Empty,
            Location = user?.Location ?? string.Empty,
            ContactNumber = user?.ContactNumber ?? string.Empty,
            Urgency = string.IsNullOrWhiteSpace(urgency) ? "Within 24 h" : urgency
        });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(NewRequestForm form)
    {
        var user = User.Identity?.IsAuthenticated == true ? await _userManager.GetUserAsync(User) : null;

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

        string? proofFileName = null;
        if (form.MedicalProof != null && form.MedicalProof.Length > 0)
        {
            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp", ".pdf" };
            var ext = Path.GetExtension(form.MedicalProof.FileName).ToLowerInvariant();
            if (!allowed.Contains(ext))
            {
                ModelState.AddModelError(nameof(form.MedicalProof), "Upload a JPG, PNG, WebP, or PDF file.");
                SetMyDetails(user);
                return View(form);
            }

            if (form.MedicalProof.Length > 5 * 1024 * 1024)
            {
                ModelState.AddModelError(nameof(form.MedicalProof), "File must be 5 MB or smaller.");
                SetMyDetails(user);
                return View(form);
            }

            var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
            var uploadsDir = Path.Combine(webRoot, "uploads", "proofs");
            Directory.CreateDirectory(uploadsDir);

            proofFileName = $"{Guid.NewGuid()}{ext}";
            var filePath = Path.Combine(uploadsDir, proofFileName);
            using var stream = System.IO.File.Create(filePath);
            await form.MedicalProof.CopyToAsync(stream);
        }

        var request = new BloodRequest
        {
            RequesterId = user?.Id ?? string.Empty,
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
            CreatedAt = DateTime.Now,
            MedicalProofFileName = proofFileName
        };

        _db.BloodRequests.Add(request);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Your request was sent to nearby verified blood banks.";
        if (user != null)
            return RedirectToAction(nameof(Index));

        return RedirectToAction(nameof(EmergencySent), new { id = request.Id });
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> EmergencySent(int id)
    {
        var request = await _db.BloodRequests.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id);
        if (request == null) return NotFound();

        return View(request);
    }
}