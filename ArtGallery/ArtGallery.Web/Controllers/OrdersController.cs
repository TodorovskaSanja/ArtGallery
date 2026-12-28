using ArtGallery.Domain.Enums;
using ArtGallery.Domain.Models;
using ArtGallery.Service.Interface;
using ArtGallery.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ArtGallery.Web.Controllers
{
    public class OrdersController : Controller
    {
        private readonly IOrderService _orderService;
        private readonly IUserService _userService;

        public OrdersController(IOrderService orderService, IUserService userService)
        {
            _orderService = orderService;
            _userService = userService;
        }

        // GET: Orders  (admin: all orders, or one user's with /Orders/Index/5; user: only their own)
        [Authorize(Roles = nameof(Role.Admin) + "," + nameof(Role.User))]
        public IActionResult Index(Guid? id)
        {
            id = User.ResolveListOwner(_userService, id, out var allowed);
            if (!allowed)
            {
                return NotFound();
            }

            var orders = _orderService.GetAll(id);

            if (id != null)
            {
                ViewBag.usrId = id;
            }

            return View(orders);
        }

        // GET: Orders/Details/5
        [Authorize(Roles = nameof(Role.Admin) + "," + nameof(Role.User))]
        public IActionResult Details(Guid? id)
        {
            if (id == null)
            {
                return BadRequest();
            }

            var order = _orderService.GetDetails(id.Value);
            if (order == null || !User.CanAccessUser(_userService, order.UserId))
            {
                return NotFound();
            }

            return View(order);
        }

        // GET: Orders/Edit/5
        [Authorize(Roles = nameof(Role.Admin))]
        public IActionResult Edit(Guid? id)
        {
            if (id == null)
            {
                return BadRequest();
            }

            var order = _orderService.GetById(id.Value);
            if (order == null)
            {
                return NotFound();
            }

            ViewBag.UserId = new SelectList(_userService.GetAll(), "Id", "Name", order.UserId);
            return View(order);
        }

        // POST: Orders/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = nameof(Role.Admin))]
        public IActionResult Edit([Bind("Id,UserId,Name,Surname,Email,PhoneNumber,Address,City,Country,ShippingMethod,ShippingPrice,Total,WhenOrdered")] Order order)
        {
            if (ModelState.IsValid)
            {
                var updated = _orderService.Update(order);
                if (updated == null)
                {
                    return NotFound();
                }
                return RedirectToAction(nameof(Details), new { id = order.Id });
            }

            ViewBag.UserId = new SelectList(_userService.GetAll(), "Id", "Name", order.UserId);
            return View(order);
        }

        // GET: Orders/Delete/5
        [Authorize(Roles = nameof(Role.Admin))]
        public IActionResult Delete(Guid? id)
        {
            if (id == null)
            {
                return BadRequest();
            }

            var order = _orderService.GetById(id.Value);
            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        // POST: Orders/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = nameof(Role.Admin))]
        public IActionResult DeleteConfirmed(Guid id)
        {
            _orderService.Delete(id);
            return RedirectToAction(nameof(Index));
        }
    }
}
