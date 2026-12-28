using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Identity;
using ArtGallery.Service.Interface;
using ArtGallery.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ArtGallery.Web.Controllers
{
    [Authorize]
    public class ManageController : Controller
    {
        public enum ManageMessageId
        {
            ChangePasswordSuccess,
            SetPasswordSuccess,
            Error
        }

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IUserService _userService;
        private readonly IArtistService _artistService;
        private readonly IEventService _eventService;

        public ManageController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IUserService userService,
            IArtistService artistService,
            IEventService eventService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _userService = userService;
            _artistService = artistService;
            _eventService = eventService;
        }

        // GET: /Manage/Index
        // Artists and users are sent to their profile page; admins see the events waiting for approval.
        public async Task<IActionResult> Index(ManageMessageId? message)
        {
            ViewBag.StatusMessage =
                message == ManageMessageId.ChangePasswordSuccess ? "Your password has been changed."
                : message == ManageMessageId.SetPasswordSuccess ? "Your password has been set."
                : message == ManageMessageId.Error ? "An error has occurred."
                : "";

            var email = User.Identity?.Name;

            if (User.IsInRole(nameof(Role.Artist)))
            {
                var artist = _artistService.GetByEmail(email);
                if (artist != null)
                {
                    return RedirectToAction("Details", "Artists", new { id = artist.Id });
                }
            }
            else if (User.IsInRole(nameof(Role.User)))
            {
                var user = _userService.GetByEmail(email);
                if (user != null)
                {
                    return RedirectToAction("Details", "Users", new { id = user.Id });
                }
            }

            var identityUser = await _userManager.GetUserAsync(User);
            var model = new IndexViewModel
            {
                HasPassword = identityUser != null && await _userManager.HasPasswordAsync(identityUser),
                PhoneNumber = identityUser != null ? await _userManager.GetPhoneNumberAsync(identityUser) : null,
                TwoFactor = identityUser != null && await _userManager.GetTwoFactorEnabledAsync(identityUser)
            };

            ViewBag.events = _eventService.GetPendingOrderedByStartTime();

            return View(model);
        }

        // GET: /Manage/ChangePassword
        public IActionResult ChangePassword()
        {
            return View();
        }

        // POST: /Manage/ChangePassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var result = await _userManager.ChangePasswordAsync(user, model.OldPassword, model.NewPassword);
            if (result.Succeeded)
            {
                await _signInManager.RefreshSignInAsync(user);
                return RedirectToAction(nameof(Index), new { message = ManageMessageId.ChangePasswordSuccess });
            }

            AddErrors(result);
            return View(model);
        }

        // GET: /Manage/SetPassword
        public IActionResult SetPassword()
        {
            return View();
        }

        // POST: /Manage/SetPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetPassword(SetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var result = await _userManager.AddPasswordAsync(user, model.NewPassword);
            if (result.Succeeded)
            {
                await _signInManager.RefreshSignInAsync(user);
                return RedirectToAction(nameof(Index), new { message = ManageMessageId.SetPasswordSuccess });
            }

            AddErrors(result);
            return View(model);
        }

        private void AddErrors(IdentityResult result)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
        }
    }
}
