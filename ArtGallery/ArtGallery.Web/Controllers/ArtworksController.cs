using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Models;
using ArtGallery.Service.Interface;
using ArtGallery.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtGallery.Web.Controllers
{
    public class ArtworksController : Controller
    {
        private readonly IArtworkService _artworkService;
        private readonly IUserService _userService;
        private readonly IArtistService _artistService;

        public ArtworksController(IArtworkService artworkService, IUserService userService, IArtistService artistService)
        {
            _artworkService = artworkService;
            _userService = userService;
            _artistService = artistService;
        }

        // GET: Artworks
        public IActionResult Index()
        {
            var favorites = new List<Guid>();
            var cart = new List<Guid>();

            if (User.IsInRole(nameof(Role.User)))
            {
                var user = _userService.GetWithRelationsByEmail(User.Identity?.Name);
                if (user != null)
                {
                    favorites.AddRange(user.FavoriteArtworks.Select(a => a.Id));
                    cart.AddRange(user.Cart.Select(a => a.Id));
                }
            }
            HttpContext.Session.SetIdList(SessionKeys.FavoriteArtworks, favorites);
            HttpContext.Session.SetIdList(SessionKeys.Cart, cart);

            return View(_artworkService.GetAllWithArtists());
        }

        // GET: Artworks/Details/5
        public IActionResult Details(Guid? id)
        {
            if (id == null)
            {
                return BadRequest();
            }

            var artwork = _artworkService.GetDetails(id.Value);
            if (artwork == null)
            {
                return NotFound();
            }

            var favorites = new List<Guid>();
            var cart = new List<Guid>();

            if (User.IsInRole(nameof(Role.User)))
            {
                var user = _userService.GetWithRelationsByEmail(User.Identity?.Name);
                if (user != null)
                {
                    favorites.AddRange(user.FavoriteArtworks.Select(a => a.Id));
                    cart.AddRange(user.Cart.Select(a => a.Id));
                }
            }

            ViewBag.favs = favorites;
            ViewBag.cart = cart;

            return View(artwork);
        }

        // GET: Artworks/Create
        [Authorize(Roles = nameof(Role.Artist))]
        public IActionResult Create()
        {
            var artist = _artistService.GetByEmail(User.Identity?.Name);
            if (artist == null)
            {
                return NotFound();
            }

            return View(new Artwork { ArtistId = artist.Id });
        }

        // POST: Artworks/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = nameof(Role.Artist))]
        public IActionResult Create([Bind("Id,Name,ArtistId,Category,Description,Year,ImageURL,Status,Price,ArtistName")] Artwork artwork)
        {
            if (ModelState.IsValid)
            {
                var created = _artworkService.Create(artwork, User.Identity?.Name);
                if (created != null)
                {
                    return RedirectToAction(nameof(Details), new { id = created.Id });
                }
            }

            return View(artwork);
        }

        // GET: Artworks/Edit/5
        [Authorize(Roles = nameof(Role.Artist))]
        public IActionResult Edit(Guid? id)
        {
            if (id == null)
            {
                return BadRequest();
            }

            var artwork = _artworkService.GetById(id.Value);
            if (artwork == null)
            {
                return NotFound();
            }

            return View(artwork);
        }

        // POST: Artworks/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = nameof(Role.Artist))]
        public IActionResult Edit([Bind("Id,Name,ArtistId,Category,Description,Year,ImageURL,Status,Price,ArtistName")] Artwork artwork)
        {
            if (!ModelState.IsValid)
            {
                return View(artwork);
            }

            var updated = _artworkService.Update(artwork);
            if (updated == null)
            {
                return NotFound();
            }

            return RedirectToAction(nameof(Details), new { id = artwork.Id });
        }

        // GET: Artworks/Delete/5
        [Authorize(Roles = nameof(Role.Admin) + "," + nameof(Role.Artist))]
        public IActionResult Delete(Guid? id)
        {
            if (id == null)
            {
                return BadRequest();
            }

            var artwork = _artworkService.GetById(id.Value);
            if (artwork == null)
            {
                return NotFound();
            }
            return View(artwork);
        }

        // POST: Artworks/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = nameof(Role.Admin) + "," + nameof(Role.Artist))]
        public IActionResult DeleteConfirmed(Guid id)
        {
            _artworkService.Delete(id);
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = nameof(Role.User))]
        public IActionResult Favorite(Guid id)
        {
            var email = User.Identity?.Name;
            if (!string.IsNullOrEmpty(email))
            {
                _userService.FavoriteArtwork(email, id);
                HttpContext.Session.AddToIdList(SessionKeys.FavoriteArtworks, id);
            }
            return RedirectToAction(nameof(Details), new { id });
        }

        [Authorize(Roles = nameof(Role.User))]
        public IActionResult Unfavorite(Guid id)
        {
            var email = User.Identity?.Name;
            if (!string.IsNullOrEmpty(email))
            {
                _userService.UnfavoriteArtwork(email, id);
                HttpContext.Session.RemoveFromIdList(SessionKeys.FavoriteArtworks, id);
            }
            return RedirectToAction(nameof(Details), new { id });
        }

        [Authorize(Roles = nameof(Role.User))]
        public IActionResult AddToCart(Guid id)
        {
            var email = User.Identity?.Name;
            if (!string.IsNullOrEmpty(email))
            {
                _userService.AddToCart(email, id);
                HttpContext.Session.AddToIdList(SessionKeys.Cart, id);
            }
            return RedirectToAction(nameof(Details), new { id });
        }

        [Authorize(Roles = nameof(Role.User))]
        public IActionResult RemoveFromCart(Guid id)
        {
            var email = User.Identity?.Name;
            if (!string.IsNullOrEmpty(email))
            {
                _userService.RemoveFromCart(email, id);
                HttpContext.Session.RemoveFromIdList(SessionKeys.Cart, id);
            }
            return RedirectToAction(nameof(Details), new { id });
        }

        public IActionResult Filter(string category, string status, string searchString)
        {
            if (string.IsNullOrEmpty(category)) category = "All";
            if (string.IsNullOrEmpty(status)) status = "All";

            ViewBag.searchCategory = category;
            ViewBag.searchStatus = status;
            if (!string.IsNullOrEmpty(searchString))
            {
                ViewBag.searchStr = searchString;
            }

            var result = _artworkService.Filter(category, status, searchString);

            var favorites = new List<Guid>();
            if (User.IsInRole(nameof(Role.User)))
            {
                var user = _userService.GetWithRelationsByEmail(User.Identity?.Name);
                if (user != null)
                {
                    favorites.AddRange(user.FavoriteArtworks.Select(a => a.Id));
                }
            }
            HttpContext.Session.SetIdList(SessionKeys.FavoriteArtworks, favorites);

            return View(result);
        }

        [Authorize(Roles = nameof(Role.Artist))]
        public IActionResult SellArtwork(Guid id, int price)
        {
            if (_artworkService.Sell(id, price))
            {
                return RedirectToAction(nameof(Details), new { id });
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
