using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Identity;
using ArtGallery.Service.Interface;
using ArtGallery.Web.Extensions;
using ArtGallery.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ArtGallery.Web.Controllers
{
    [Authorize]
    public class AccountController : Controller
    {
        // Values of the "id" query parameter used by the register dialog.
        private const int RegisterAsUser = 1;
        private const int RegisterAsArtist = 2;

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IUserService _userService;
        private readonly IArtistService _artistService;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IUserService userService,
            IArtistService artistService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _userService = userService;
            _artistService = artistService;
        }

        // GET: /Account/Login
        [AllowAnonymous]
        public IActionResult Login(string returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        // POST: /Account/Login
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Failed logins don't count towards lockout
            var result = await _signInManager.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, lockoutOnFailure: false);

            if (result.Succeeded)
            {
                return RedirectToLocal(returnUrl);
            }
            if (result.IsLockedOut)
            {
                return View("Lockout");
            }

            ModelState.AddModelError(string.Empty, "Invalid login attempt.");
            return View(model);
        }

        // GET: /Account/Register?id=1 (art lover) | 2 (artist)
        [AllowAnonymous]
        public IActionResult Register(int? id)
        {
            HttpContext.Session.SetInt32(SessionKeys.RegisterRole, id ?? 0);
            return View();
        }

        // POST: /Account/Register
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = new ApplicationUser { UserName = model.Email, Email = model.Email };
            var result = await _userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
            {
                AddErrors(result);
                return View(model);
            }

            await _signInManager.SignInAsync(user, isPersistent: false);

            HttpContext.Session.SetString(SessionKeys.RegisterEmail, model.Email);

            var roleId = HttpContext.Session.GetInt32(SessionKeys.RegisterRole) ?? 0;
            if (roleId == RegisterAsUser)
                return RedirectToAction("Create", "Users");
            if (roleId == RegisterAsArtist)
                return RedirectToAction("Create", "Artists");

            return RedirectToAction(nameof(AddUserToRole));
        }

        // Called after the profile (User / Artist) has been created during registration.
        public async Task<IActionResult> AddUserToRole()
        {
            var email = HttpContext.Session.GetString(SessionKeys.RegisterEmail) ?? User.Identity?.Name;
            if (string.IsNullOrEmpty(email))
            {
                return RedirectToAction("Index", "Home");
            }

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                return NotFound("There is no user with email " + email);
            }

            var roleId = HttpContext.Session.GetInt32(SessionKeys.RegisterRole) ?? 0;
            IActionResult redirect;

            if (roleId == RegisterAsUser)
            {
                var profile = _userService.GetByEmail(email);
                await AddToRoleIfMissing(user, nameof(Role.User));
                redirect = profile != null
                    ? RedirectToAction("Details", "Users", new { id = profile.Id })
                    : RedirectToAction("Index", "Home");
            }
            else if (roleId == RegisterAsArtist)
            {
                var profile = _artistService.GetByEmail(email);
                await AddToRoleIfMissing(user, nameof(Role.Artist));
                redirect = profile != null
                    ? RedirectToAction("Details", "Artists", new { id = profile.Id })
                    : RedirectToAction("Index", "Home");
            }
            else
            {
                // NOTE: same behaviour as the old app - registering without choosing a type creates an Admin.
                await AddToRoleIfMissing(user, nameof(Role.Admin));
                redirect = RedirectToAction("Index", "Home");
            }

            // Re-issue the cookie so the new role is active immediately (no need to log out and in again).
            await _signInManager.RefreshSignInAsync(user);

            HttpContext.Session.Remove(SessionKeys.RegisterEmail);
            HttpContext.Session.Remove(SessionKeys.RegisterRole);

            return redirect;
        }

        // GET: /Account/ConfirmEmail
        [AllowAnonymous]
        public async Task<IActionResult> ConfirmEmail(string userId, string code)
        {
            if (userId == null || code == null)
            {
                return View("Error");
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return View("Error");
            }

            var result = await _userManager.ConfirmEmailAsync(user, code);
            return View(result.Succeeded ? "ConfirmEmail" : "Error");
        }

        // GET: /Account/ForgotPassword
        [AllowAnonymous]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        // POST: /Account/ForgotPassword
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.FindByNameAsync(model.Email);
                if (user == null || !await _userManager.IsEmailConfirmedAsync(user))
                {
                    // Don't reveal that the user does not exist or is not confirmed
                    return View("ForgotPasswordConfirmation");
                }

                // No email sender is configured (same as the old app). To enable password reset:
                // var code = await _userManager.GeneratePasswordResetTokenAsync(user);
                // var callbackUrl = Url.Action("ResetPassword", "Account", new { code }, Request.Scheme);
                // ...send callbackUrl by email...
                return View("ForgotPasswordConfirmation");
            }

            return View(model);
        }

        // GET: /Account/ForgotPasswordConfirmation
        [AllowAnonymous]
        public IActionResult ForgotPasswordConfirmation()
        {
            return View();
        }

        // GET: /Account/ResetPassword
        [AllowAnonymous]
        public IActionResult ResetPassword(string code)
        {
            return code == null ? View("Error") : View(new ResetPasswordViewModel { Code = code });
        }

        // POST: /Account/ResetPassword
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByNameAsync(model.Email);
            if (user == null)
            {
                // Don't reveal that the user does not exist
                return RedirectToAction(nameof(ResetPasswordConfirmation));
            }

            var result = await _userManager.ResetPasswordAsync(user, model.Code, model.Password);
            if (result.Succeeded)
            {
                return RedirectToAction(nameof(ResetPasswordConfirmation));
            }

            AddErrors(result);
            return View(model);
        }

        // GET: /Account/ResetPasswordConfirmation
        [AllowAnonymous]
        public IActionResult ResetPasswordConfirmation()
        {
            return View();
        }

        // POST: /Account/LogOff
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LogOff()
        {
            await _signInManager.SignOutAsync();
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }

        #region Helpers

        private async Task AddToRoleIfMissing(ApplicationUser user, string role)
        {
            if (!await _userManager.IsInRoleAsync(user, role))
            {
                await _userManager.AddToRoleAsync(user, role);
            }
        }

        private void AddErrors(IdentityResult result)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
        }

        private IActionResult RedirectToLocal(string returnUrl)
        {
            if (Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Index", "Home");
        }

        #endregion
    }
}
