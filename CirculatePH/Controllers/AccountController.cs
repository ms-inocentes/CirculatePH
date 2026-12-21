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
    private readonly IConfiguration _config;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        AppDbContext db,
        IWebHostEnvironment env,
        IConfiguration config)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _db = db;
        _env = env;
        _config = config;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Login(UserRole role = UserRole.User, string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return await RedirectByRoleAsync(await _userManager.GetUserAsync(User));

        return View(new LoginViewModel { Role = role, ReturnUrl = returnUrl });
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
            var user = await _userManager.FindByEmailAsync(email);

            // The account type picked on the access page has to match the real account.
            if (user == null || !await _userManager.IsInRoleAsync(user, model.Role.ToString()))
            {
                await _signInManager.SignOutAsync();
                ModelState.AddModelError(string.Empty,
                    $"This account is not a {RoleLabel(model.Role)} account. Choose the right account type above.");
                return View(model);
            }

            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                return LocalRedirect(model.ReturnUrl);

            return await RedirectByRoleAsync(user);
        }

        if (result.IsLockedOut)
        {
            // An admin-suspended account is locked until the year 9999; failed-password
            // lockouts last minutes. Only tell people about a suspension if they know
            // the password, so the message doesn't reveal which emails have accounts.
            var locked = await _userManager.FindByEmailAsync(email);
            var suspended = locked?.LockoutEnd != null && locked.LockoutEnd.Value > DateTimeOffset.UtcNow.AddYears(1);

            if (suspended && await _userManager.CheckPasswordAsync(locked!, model.Password))
                ModelState.AddModelError(string.Empty, "This account has been suspended. Please contact a CirculatePH administrator.");
            else
                ModelState.AddModelError(string.Empty, "Too many failed attempts. Please try again in a few minutes.");
        }
        else
        {
            ModelState.AddModelError(string.Empty, "Incorrect email or password.");
        }

        return View(model);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Register(UserRole role = UserRole.User)
    {
        if (User.Identity?.IsAuthenticated == true)
            return await RedirectByRoleAsync(await _userManager.GetUserAsync(User));

        return RegisterView(new SignUpViewModel { Role = role });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(SignUpViewModel model)
    {
        switch (model.Role)
        {
            case UserRole.User:
                if (!model.BirthDate.HasValue)
                    ModelState.AddModelError(nameof(model.BirthDate), "This field is required.");
                else if (model.BirthDate.Value.Date > DateTime.Today)
                    ModelState.AddModelError(nameof(model.BirthDate), "Birth date cannot be in the future.");

                if (string.IsNullOrWhiteSpace(model.Location))
                    ModelState.AddModelError(nameof(model.Location), "This field is required.");

                // Blood type is optional: blood banks test it at every donation anyway.
                if (!string.IsNullOrEmpty(model.BloodType) && !BloodTypes.All.Contains(model.BloodType))
                    ModelState.AddModelError(nameof(model.BloodType), "Choose a valid blood type.");
                break;

            case UserRole.BloodBank:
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
                break;

            case UserRole.Admin:
                if (!AdminAccessCode.IsEnabled(_config))
                {
                    ModelState.AddModelError(string.Empty, "Admin sign-up is not turned on for this site.");
                }
                else if (!AdminAccessCode.IsValid(_config, model.AdminAccessCode))
                {
                    // Slow down guessing of the access code.
                    await Task.Delay(1000);
                    ModelState.AddModelError(nameof(model.AdminAccessCode), "That access code isn't correct.");
                }
                break;

            default:
                model.Role = UserRole.User;
                break;
        }

        if (!ModelState.IsValid)
            return RegisterView(model);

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
            user.BloodType = model.BloodType ?? string.Empty;
        }
        else if (model.Role == UserRole.BloodBank)
        {
            user.Location = model.Address.Trim();
        }

        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return RegisterView(model);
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
        else if (model.Role == UserRole.Admin)
        {
            await _userManager.AddToRoleAsync(user, "Admin");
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

    private IActionResult RegisterView(SignUpViewModel model)
    {
        ViewData["AdminSignUpEnabled"] = AdminAccessCode.IsEnabled(_config);
        return View("Register", model);
    }

    private static string RoleLabel(UserRole role) => role switch
    {
        UserRole.BloodBank => "Blood Bank",
        UserRole.Admin => "Admin",
        _ => "Donor / Requester"
    };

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
