using ArtGallery.Domain.Common;
using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Models;
using ArtGallery.Domain.Identity;
using ArtGallery.Service.Interface;
using ArtGallery.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ArtGallery.Web.Controllers
{
    public class ArtistsController : Controller
    {
        private readonly IArtistService _artistService;
        private readonly IUserService _userService;
        private readonly IEventService _eventService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public ArtistsController(
            IArtistService artistService,
            IUserService userService,
            IEventService eventService,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager)
        {
            _artistService = artistService;
            _userService = userService;
            _eventService = eventService;
            _userManager = userManager;
            _signInManager = signInManager;
        }

        // GET: Artists
        public IActionResult Index()
        {
            var followed = new List<Guid>();

            if (User.IsInRole(nameof(Role.User)))
            {
                var user = _userService.GetWithRelationsByEmail(User.Identity?.Name);
                if (user != null)
                {
                    followed.AddRange(user.FollowedArtists.Select(a => a.Id));
                }
            }
            HttpContext.Session.SetIdList(SessionKeys.FollowedArtists, followed);

            return View(_artistService.GetAllWithCounts());
        }

        // GET: Artists/Details/5
        public IActionResult Details(Guid? id)
        {
            if (id == null)
            {
                return BadRequest();
            }

            var artist = _artistService.GetDetails(id.Value);
            if (artist == null)
            {
                return NotFound();
            }

            var followed = new List<Guid>();
            var favorites = new List<Guid>();

            if (User.IsInRole(nameof(Role.User)))
            {
                var user = _userService.GetWithRelationsByEmail(User.Identity?.Name);
                if (user != null)
                {
                    followed.AddRange(user.FollowedArtists.Select(a => a.Id));
                    favorites.AddRange(user.FavoriteArtworks.Select(a => a.Id));
                }
            }
            HttpContext.Session.SetIdList(SessionKeys.FollowedArtists, followed);
            HttpContext.Session.SetIdList(SessionKeys.FavoriteArtworks, favorites);

            _eventService.RejectExpiredPendingEvents(artist.Events);

            return View(artist);
        }

        // GET: Artists/Create  (second step of registering as an artist)
        public IActionResult Create()
        {
            var artist = new Artist
            {
                Email = HttpContext.Session.GetString(SessionKeys.RegisterEmail),
                NumFollowers = 0
            };
            return View(artist);
        }

        // POST: Artists/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create([Bind("Id,Name,Surname,Email,Biography,ImageURL,NumFollowers")] Artist artist)
        {
            if (!ModelState.IsValid)
            {
                return View(artist);
            }

            _artistService.Create(artist);
            HttpContext.Session.SetString("profile-picture", artist.ImageURL ?? Constants.ProfilePicture);

            return RedirectToAction("AddUserToRole", "Account");
        }

        // GET: Artists/Edit/5
        [Authorize(Roles = nameof(Role.Artist))]
        public IActionResult Edit(Guid? id)
        {
            if (id == null)
            {
                return BadRequest();
            }

            var artist = _artistService.GetById(id.Value);
            if (artist == null)
            {
                return NotFound();
            }
            return View(artist);
        }

        // POST: Artists/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = nameof(Role.Artist))]
        public IActionResult Edit([Bind("Id,Name,Surname,Email,Biography,ImageURL,NumFollowers")] Artist artist)
        {
            if (!ModelState.IsValid)
            {
                return View(artist);
            }

            var updated = _artistService.Update(artist);
            if (updated == null)
            {
                return NotFound();
            }

            return RedirectToAction(nameof(Details), new { id = artist.Id });
        }

        // GET: Artists/Delete/5
        [Authorize(Roles = nameof(Role.Admin) + "," + nameof(Role.Artist))]
        public IActionResult Delete(Guid? id)
        {
            if (id == null)
            {
                return BadRequest();
            }

            var artist = _artistService.GetById(id.Value);
            if (artist == null)
            {
                return NotFound();
            }
            return View(artist);
        }

        // POST: Artists/Delete/5
        // Deletes the artist profile and its login account. Artworks and events are kept but unlinked.
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = nameof(Role.Admin) + "," + nameof(Role.Artist))]
        public async Task<IActionResult> DeleteConfirmed(Guid id)
        {
            var artist = _artistService.GetById(id);
            if (artist == null)
            {
                return NotFound();
            }

            var isOwnAccount = string.Equals(artist.Email, User.Identity?.Name, StringComparison.OrdinalIgnoreCase);
            if (!isOwnAccount && !User.IsInRole(nameof(Role.Admin)))
            {
                return Forbid();
            }

            var email = artist.Email;
            var identityUser = await _userManager.FindByEmailAsync(email);

            _artistService.DeleteProfile(email);

            if (identityUser != null)
            {
                await _userManager.DeleteAsync(identityUser);
            }

            if (isOwnAccount)
            {
                await _signInManager.SignOutAsync();
                HttpContext.Session.Clear();
            }

            return RedirectToAction("Index", "Home");
        }

        [Authorize(Roles = nameof(Role.User))]
        public IActionResult FollowArtist(Guid id)
        {
            var email = User.Identity?.Name;
            if (!string.IsNullOrEmpty(email))
            {
                _artistService.Follow(email, id);
                HttpContext.Session.AddToIdList(SessionKeys.FollowedArtists, id);
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [Authorize(Roles = nameof(Role.User))]
        public IActionResult UnfollowArtist(Guid id)
        {
            var email = User.Identity?.Name;
            if (!string.IsNullOrEmpty(email))
            {
                _artistService.Unfollow(email, id);
                HttpContext.Session.RemoveFromIdList(SessionKeys.FollowedArtists, id);
            }

            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
