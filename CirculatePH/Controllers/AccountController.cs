using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using CirculatePH.Data;
using CirculatePH.Models;
using CirculatePH.Services;

namespace CirculatePH.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        AppDbContext db,
        IWebHostEnvironment env)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _db = db;
        _env = env;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return await RedirectByRoleAsync(await _userManager.GetUserAsync(User));

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var email = model.EmailAddress.Trim();
        var result = await _signInManager.PasswordSignInAsync(email, model.Password, model.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                return LocalRedirect(model.ReturnUrl);

            return await RedirectByRoleAsync(await _userManager.FindByEmailAsync(email));
        }

        if (result.IsLockedOut)
            ModelState.AddModelError(string.Empty, "Too many failed attempts. Please try again in a few minutes.");
        else
            ModelState.AddModelError(string.Empty, "Incorrect email or password.");

        return View(model);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Register(UserRole role = UserRole.User)
    {
        if (User.Identity?.IsAuthenticated == true)
            return await RedirectByRoleAsync(await _userManager.GetUserAsync(User));

        // Admin accounts cannot be created from the sign-up page.
        return View(new SignUpViewModel { Role = role == UserRole.BloodBank ? UserRole.BloodBank : UserRole.User });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(SignUpViewModel model)
    {
        if (model.Role != UserRole.BloodBank)
            model.Role = UserRole.User;

        if (model.Role == UserRole.User)
        {
            if (!model.BirthDate.HasValue)
                ModelState.AddModelError(nameof(model.BirthDate), "This field is required.");
            else if (model.BirthDate.Value.Date > DateTime.Today)
                ModelState.AddModelError(nameof(model.BirthDate), "Birth date cannot be in the future.");

            if (string.IsNullOrWhiteSpace(model.Location))
                ModelState.AddModelError(nameof(model.Location), "This field is required.");

            if (!BloodTypes.All.Contains(model.BloodType))
                ModelState.AddModelError(nameof(model.BloodType), "Choose a valid blood type.");
        }
        else
        {
            if (string.IsNullOrWhiteSpace(model.Classification))
                ModelState.AddModelError(nameof(model.Classification), "This field is required.");

            if (string.IsNullOrWhiteSpace(model.Address))
                ModelState.AddModelError(nameof(model.Address), "This field is required.");

            if (model.Logo != null)
            {
                var logoError = await LogoStorage.ValidateAsync(model.Logo);
                if (logoError != null)
                    ModelState.AddModelError(nameof(model.Logo), logoError);
            }
        }

        if (!ModelState.IsValid)
            return View(model);

        var email = model.EmailAddress.Trim();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = model.FullName.Trim(),
            ContactNumber = model.ContactNumber.Trim()
        };

        if (model.Role == UserRole.User)
        {
            user.BirthDate = model.BirthDate;
            user.Location = model.Location.Trim();
            user.BloodType = model.BloodType;
        }
        else
        {
            user.Location = model.Address.Trim();
        }

        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        if (model.Role == UserRole.BloodBank)
        {
            await _userManager.AddToRoleAsync(user, "BloodBank");

            string? logoFileName = null;
            if (model.Logo != null)
            {
                var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
                logoFileName = await LogoStorage.SaveAsync(model.Logo, webRoot);
            }

            // New blood banks stay hidden from donors until an admin verifies them.
            _db.BloodBanks.Add(new BloodBankCenter
            {
                LogoFileName = logoFileName,
                OwnerUserId = user.Id,
                Name = user.FullName,
                Classification = model.Classification,
                Address = model.Address.Trim(),
                Hotline = user.ContactNumber,
                EmailAddress = email,
                IsVerified = false
            });
            await _db.SaveChangesAsync();
        }
        else
        {
            await _userManager.AddToRoleAsync(user, "User");
        }

        await _signInManager.SignInAsync(user, isPersistent: false);
        return await RedirectByRoleAsync(user);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }

    private async Task<IActionResult> RedirectByRoleAsync(ApplicationUser? user)
    {
        if (user != null)
        {
            if (await _userManager.IsInRoleAsync(user, "Admin"))
                return RedirectToAction("Index", "Admin");

            if (await _userManager.IsInRoleAsync(user, "BloodBank"))
                return RedirectToAction("Index", "BloodBank");
        }

        return RedirectToAction("Index", "Home");
    }
}
