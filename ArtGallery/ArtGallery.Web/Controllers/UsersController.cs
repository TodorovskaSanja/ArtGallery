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
    public class UsersController : Controller
    {
        private readonly IUserService _userService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public UsersController(
            IUserService userService,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager)
        {
            _userService = userService;
            _userManager = userManager;
            _signInManager = signInManager;
        }

        // GET: Users
        [Authorize(Roles = nameof(Role.Admin))]
        public IActionResult Index()
        {
            return View(_userService.GetAll());
        }

        // GET: Users/Details/5
        public IActionResult Details(Guid? id)
        {
            if (id == null)
            {
                return BadRequest();
            }

            var user = _userService.GetDetails(id.Value);
            if (user == null)
            {
                return NotFound();
            }

            return View(user);
        }

        // GET: Users/Create  (second step of registering as an art lover / collector)
        public IActionResult Create()
        {
            var user = new User
            {
                Email = HttpContext.Session.GetString(SessionKeys.RegisterEmail)
            };
            return View(user);
        }

        // POST: Users/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create([Bind("Id,Name,Surname,Email,ImageURL")] User user)
        {
            if (!ModelState.IsValid)
            {
                return View(user);
            }

            _userService.Create(user);
            return RedirectToAction("AddUserToRole", "Account");
        }

        // GET: Users/Edit/5
        [Authorize(Roles = nameof(Role.User))]
        public IActionResult Edit(Guid? id)
        {
            if (id == null)
            {
                return BadRequest();
            }

            if (!User.CanAccessUser(_userService, id))
            {
                return NotFound();
            }

            var user = _userService.GetById(id.Value);
            if (user == null)
            {
                return NotFound();
            }

            return View(user);
        }

        // POST: Users/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = nameof(Role.User))]
        public IActionResult Edit([Bind("Id,Name,Surname,Email,ImageURL")] User user)
        {
            if (!User.CanAccessUser(_userService, user.Id))
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(user);
            }

            var updated = _userService.Update(user);
            if (updated == null)
            {
                return NotFound();
            }

            return RedirectToAction(nameof(Details), new { id = user.Id });
        }

        // GET: Users/Delete/5
        [Authorize(Roles = nameof(Role.Admin) + "," + nameof(Role.User))]
        public IActionResult Delete(Guid? id)
        {
            if (id == null)
            {
                return BadRequest();
            }

            if (!User.CanAccessUser(_userService, id))
            {
                return NotFound();
            }

            var user = _userService.GetById(id.Value);
            if (user == null)
            {
                return NotFound();
            }

            return View(user);
        }

        // POST: Users/Delete/5
        // Deletes the profile and its login account. Orders and tickets are kept but unlinked.
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = nameof(Role.Admin) + "," + nameof(Role.User))]
        public async Task<IActionResult> DeleteConfirmed(Guid id)
        {
            var user = _userService.GetById(id);
            if (user == null)
            {
                return NotFound();
            }

            var isOwnAccount = string.Equals(user.Email, User.Identity?.Name, StringComparison.OrdinalIgnoreCase);
            if (!isOwnAccount && !User.IsInRole(nameof(Role.Admin)))
            {
                return Forbid();
            }

            var email = user.Email;
            var identityUser = await _userManager.FindByEmailAsync(email);

            _userService.DeleteProfile(email);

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
        public IActionResult Cart(Guid id)
        {
            if (!User.CanAccessUser(_userService, id))
            {
                return NotFound();
            }

            var model = _userService.GetWithCart(id);
            if (model == null)
            {
                return NotFound();
            }
            return View(model);
        }

        [Authorize(Roles = nameof(Role.User))]
        public IActionResult Favorites(Guid id)
        {
            if (!User.CanAccessUser(_userService, id))
            {
                return NotFound();
            }

            var model = _userService.GetWithFavorites(id);
            if (model == null)
            {
                return NotFound();
            }
            return View(model);
        }

        // GET: Users/Checkout/5
        [Authorize(Roles = nameof(Role.User))]
        public IActionResult Checkout(Guid id)
        {
            if (!User.CanAccessUser(_userService, id))
            {
                return NotFound();
            }

            var user = _userService.GetWithCart(id);
            if (user == null)
            {
                return NotFound();
            }

            var subtotal = PopulateCheckoutViewBag(user);

            var model = new Order
            {
                UserId = user.Id,
                Name = user.Name,
                Surname = user.Surname,
                Email = user.Email,
                ShippingPrice = 0,
                Total = subtotal
            };

            return View(model);
        }

        // POST: Users/Checkout
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = nameof(Role.User))]
        public IActionResult Checkout([Bind("Id,UserId,Name,Surname,Email,PhoneNumber,Address,City,Country,ShippingMethod,ShippingPrice,Total,WhenOrdered")] Order order)
        {
            if (order.UserId == null)
            {
                return BadRequest();
            }

            // The user id comes from a hidden field, so it could be someone else's
            if (!User.CanAccessUser(_userService, order.UserId))
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                var created = _userService.Checkout(order.UserId.Value, order);
                if (created == null)
                {
                    return NotFound();
                }

                HttpContext.Session.SetIdList(SessionKeys.Cart, new List<Guid>());
                TempData["alertMessage"] = "Thank you. Your order has been received and will be processed soon.";

                return RedirectToAction("Details", "Orders", new { id = created.Id });
            }

            // The view needs the cart again to render the summary.
            var user = _userService.GetWithCart(order.UserId.Value);
            if (user == null)
            {
                return NotFound();
            }
            PopulateCheckoutViewBag(user);

            return View(order);
        }

        private int PopulateCheckoutViewBag(User user)
        {
            var subtotal = user.Cart.Sum(item => item.Price);
            ViewBag.subtotal = subtotal;
            ViewBag.usr = user;
            return subtotal;
        }
    }
}
