using ArtGallery.Domain.DTO;
using ArtGallery.Domain.Identity;
using ArtGallery.Service.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ArtGallery.Web.Controllers.Api
{
    // User (art lover / collector) accounts, for admins.
    [Route("api/users")]
    [Authorize(Roles = AdminRole)]
    public class UsersApiController : ApiControllerBase
    {
        private readonly IUserService _userService;
        private readonly UserManager<ApplicationUser> _userManager;

        public UsersApiController(IUserService userService, UserManager<ApplicationUser> userManager)
        {
            _userService = userService;
            _userManager = userManager;
        }

        [HttpGet]
        public ActionResult<List<UserDto>> GetAll()
        {
            return _userService.GetAll().Select(UserDto.From).ToList();
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<UserDto> Get(Guid id)
        {
            var user = _userService.GetById(id);
            if (user == null) return NotFound();

            return UserDto.From(user);
        }

        // Deletes the user's profile and login. Orders and tickets are kept but unlinked.
        [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(Guid id)
        {
            var user = _userService.GetById(id);
            if (user == null) return NotFound();

            var email = user.Email;
            var identityUser = await _userManager.FindByEmailAsync(email);

            _userService.DeleteProfile(email);
            if (identityUser != null)
            {
                await _userManager.DeleteAsync(identityUser);
            }

            return NoContent();
        }
    }
}
