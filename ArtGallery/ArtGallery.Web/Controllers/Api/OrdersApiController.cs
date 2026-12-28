using ArtGallery.Domain.DTO;
using ArtGallery.Service.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtGallery.Web.Controllers.Api
{
    // Orders: admins see all of them, users see their own. New orders are made with POST /api/me/checkout.
    [Route("api/orders")]
    [Authorize(Roles = AdminRole + "," + UserRole)]
    public class OrdersApiController : ApiControllerBase
    {
        private readonly IOrderService _orderService;
        private readonly IUserService _userService;

        public OrdersApiController(IOrderService orderService, IUserService userService)
        {
            _orderService = orderService;
            _userService = userService;
        }

        [HttpGet]
        public ActionResult<List<OrderDto>> GetAll()
        {
            Guid? userId = null;
            if (!IsAdmin)
            {
                var user = _userService.GetByEmail(CurrentEmail);
                if (user == null) return new List<OrderDto>();
                userId = user.Id;
            }

            return _orderService.GetAll(userId)
                .OrderByDescending(o => o.WhenOrdered)
                .Select(OrderDto.From)
                .ToList();
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<OrderDto> Get(Guid id)
        {
            var order = _orderService.GetDetails(id);
            if (order == null) return NotFound();
            if (!IsAdmin && (order.User == null || !IsCurrentEmail(order.User.Email))) return ForbidApi();

            return OrderDto.From(order);
        }

        [HttpDelete("{id:guid}")]
        [Authorize(Roles = AdminRole)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public IActionResult Delete(Guid id)
        {
            if (_orderService.GetById(id) == null) return NotFound();

            _orderService.Delete(id);
            return NoContent();
        }
    }
}
