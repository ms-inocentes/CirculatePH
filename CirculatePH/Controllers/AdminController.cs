using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CirculatePH.Data;
using CirculatePH.Models;

namespace CirculatePH.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _db;

    public AdminController(UserManager<ApplicationUser> userManager, AppDbContext db)
    {
        _userManager = userManager;
        _db = db;
    }

    // ---------- Dashboard ----------

    public async Task<IActionResult> Index()
    {
        var vm = new AdminDashboardViewModel
        {
            DonorCount = (await _userManager.GetUsersInRoleAsync("User")).Count,
            BloodBankCount = await _db.BloodBanks.CountAsync(),
            PendingBloodBankCount = await _db.BloodBanks.CountAsync(b => !b.IsVerified),
            ActiveRequestCount = await _db.BloodRequests.CountAsync(r => r.Status == "Active"),
            EmergencyRequestCount = await _db.BloodRequests.CountAsync(r => r.Status == "Active" && r.Urgency == "Emergency"),
            UnverifiedRequestCount = await _db.BloodRequests.CountAsync(r => r.Status == "Active" && r.VerificationTag == "Pending"),
            PendingBanks = await _db.BloodBanks.AsNoTracking()
                .Where(b => !b.IsVerified)
                .OrderBy(b => b.Id)
                .Take(5)
                .ToListAsync(),
            UnverifiedRequests = await _db.BloodRequests.AsNoTracking()
                .Where(r => r.Status == "Active" && r.VerificationTag == "Pending")
                .OrderByDescending(r => r.Urgency == "Emergency")
                .ThenBy(r => r.CreatedAt)
                .Take(5)
                .ToListAsync()
        };

        return View(vm);
    }

    // ---------- Blood banks ----------

    public async Task<IActionResult> Banks(string? filter = null)
    {
        filter = Normalize(filter, "pending", "pending", "verified", "all");

        var query = _db.BloodBanks.AsNoTracking().AsQueryable();
        if (filter == "pending") query = query.Where(b => !b.IsVerified);
        if (filter == "verified") query = query.Where(b => b.IsVerified);

        var banks = await query.OrderBy(b => b.IsVerified).ThenBy(b => b.Name).ToListAsync();

        // Show the email each owner logs in with (sample banks have no owner).
        var ownerIds = banks.Where(b => b.OwnerUserId != null).Select(b => b.OwnerUserId!).Distinct().ToList();
        var owners = await _db.Users.AsNoTracking()
            .Where(u => ownerIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Email ?? string.Empty);

        return View(new AdminBanksViewModel
        {
            Filter = filter,
            Banks = banks.Select(b => new AdminBankRow
            {
                Bank = b,
                OwnerEmail = b.OwnerUserId != null && owners.TryGetValue(b.OwnerUserId, out var email) ? email : b.EmailAddress
            }).ToList()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetBankVerified(int id, bool verified, string? filter = null)
    {
        var bank = await _db.BloodBanks.FindAsync(id);
        if (bank == null) return NotFound();

        bank.IsVerified = verified;
        await _db.SaveChangesAsync();

        TempData["Success"] = verified
            ? $"{bank.Name} is verified and now visible to donors."
            : $"{bank.Name} is no longer verified and is hidden from donors.";
        return RedirectToAction(nameof(Banks), new { filter });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetBankLocation(int id, string? latitude, string? longitude, string? filter = null)
    {
        var bank = await _db.BloodBanks.FindAsync(id);
        if (bank == null) return NotFound();

        // Coordinates are typed with a "." decimal point, whatever the server's culture is.
        var okLat = double.TryParse(latitude?.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var lat);
        var okLng = double.TryParse(longitude?.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var lng);

        if (!okLat || !okLng || lat < -90 || lat > 90 || lng < -180 || lng > 180)
        {
            TempData["Error"] = "Enter a valid latitude (-90 to 90) and longitude (-180 to 180), for example 14.5995 and 120.9842.";
        }
        else
        {
            bank.Latitude = lat;
            bank.Longitude = lng;
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Saved the location of {bank.Name}. It can now appear in nearby searches.";
        }

        return RedirectToAction(nameof(Banks), new { filter });
    }

    // ---------- Blood requests ----------

    public async Task<IActionResult> Requests(string? filter = null)
    {
        filter = Normalize(filter, "pending", "pending", "verified", "rejected", "all");

        var query = _db.BloodRequests.AsNoTracking().AsQueryable();
        if (filter == "pending") query = query.Where(r => r.VerificationTag == "Pending");
        if (filter == "verified") query = query.Where(r => r.VerificationTag == "Verified");
        if (filter == "rejected") query = query.Where(r => r.VerificationTag == "Rejected");

        var requests = await query
            .OrderByDescending(r => r.Status == "Active" && r.Urgency == "Emergency")
            .ThenByDescending(r => r.CreatedAt)
            .Take(200)
            .ToListAsync();

        return View(new AdminRequestsViewModel { Filter = filter, Requests = requests });
    }

    // decision: "verify", "reject" or "reset" (back to pending, for fixing a mistake).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewRequest(int id, string decision, string? reason, string? filter = null)
    {
        var request = await _db.BloodRequests.FindAsync(id);
        if (request == null) return NotFound();

        switch (decision)
        {
            case "verify":
                request.VerificationTag = "Verified";
                TempData["Success"] = $"Request for {request.PatientName} marked as verified.";
                break;

            case "reject":
                request.VerificationTag = "Rejected";
                request.Status = "Declined";
                var cleaned = reason?.Trim();
                request.DeclineReason = string.IsNullOrEmpty(cleaned)
                    ? "We couldn't verify this request."
                    : (cleaned.Length > 200 ? cleaned[..200] : cleaned);
                TempData["Success"] = $"Request for {request.PatientName} was rejected. The requester can see the reason.";
                break;

            case "reset":
                if (request.VerificationTag == "Rejected" && request.Status == "Declined")
                {
                    request.Status = "Active";
                    request.DeclineReason = null;
                }
                request.VerificationTag = "Pending";
                TempData["Success"] = $"Request for {request.PatientName} is back to pending.";
                break;

            default:
                return BadRequest();
        }

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Requests), new { filter });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CloseRequest(int id, string? filter = null)
    {
        var request = await _db.BloodRequests.FindAsync(id);
        if (request == null) return NotFound();

        request.Status = "Past";
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Request for {request.PatientName} was closed.";
        return RedirectToAction(nameof(Requests), new { filter });
    }

    // ---------- Users ----------

    public async Task<IActionResult> Users(string? filter = null)
    {
        filter = Normalize(filter, "all", "all", "User", "BloodBank", "Admin");
        var currentId = _userManager.GetUserId(User);

        var query = from u in _db.Users.AsNoTracking()
                    join ur in _db.UserRoles on u.Id equals ur.UserId
                    join r in _db.Roles on ur.RoleId equals r.Id
                    select new { u.Id, u.FullName, u.Email, Role = r.Name, u.CreatedAt, u.LockoutEnd };

        if (filter != "all")
            query = query.Where(x => x.Role == filter);

        var rows = await query.OrderByDescending(x => x.CreatedAt).Take(300).ToListAsync();

        return View(new AdminUsersViewModel
        {
            Filter = filter,
            Users = rows.Select(x => new AdminUserRow
            {
                Id = x.Id,
                FullName = x.FullName,
                Email = x.Email ?? string.Empty,
                Role = x.Role ?? string.Empty,
                CreatedAt = x.CreatedAt,
                // Suspensions are locks that last for years; failed-password locks last minutes.
                IsSuspended = x.LockoutEnd.HasValue && x.LockoutEnd.Value > DateTimeOffset.UtcNow.AddYears(1),
                IsCurrentUser = x.Id == currentId
            }).ToList()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetSuspended(string id, bool suspended, string? filter = null)
    {
        var target = await _userManager.FindByIdAsync(id);
        if (target == null) return NotFound();

        if (target.Id == _userManager.GetUserId(User))
        {
            TempData["Error"] = "You can't suspend your own account.";
            return RedirectToAction(nameof(Users), new { filter });
        }

        if (suspended)
        {
            await _userManager.SetLockoutEnabledAsync(target, true);
            await _userManager.SetLockoutEndDateAsync(target, DateTimeOffset.UtcNow.AddYears(100));

            // Invalidates their sign-in cookie, so they're signed out within a minute.
            await _userManager.UpdateSecurityStampAsync(target);

            // A suspended blood bank must not stay listed for donors.
            var banks = await _db.BloodBanks.Where(b => b.OwnerUserId == target.Id && b.IsVerified).ToListAsync();
            foreach (var bank in banks)
                bank.IsVerified = false;
            if (banks.Count > 0)
                await _db.SaveChangesAsync();

            TempData["Success"] = banks.Count > 0
                ? $"{target.FullName} was suspended and their blood bank was hidden from donors."
                : $"{target.FullName} was suspended.";
        }
        else
        {
            await _userManager.SetLockoutEndDateAsync(target, null);
            await _userManager.ResetAccessFailedCountAsync(target);

            TempData["Success"] = $"{target.FullName} can log in again. A blood bank has to be verified again to be listed.";
        }

        return RedirectToAction(nameof(Users), new { filter });
    }

    // Keeps only filter values we expect, so the query string can't select anything else.
    private static string Normalize(string? value, string fallback, params string[] allowed)
    {
        return allowed.FirstOrDefault(a => string.Equals(a, value, StringComparison.OrdinalIgnoreCase)) ?? fallback;
    }
}
