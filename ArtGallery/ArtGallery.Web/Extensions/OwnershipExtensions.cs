using System.Security.Claims;
using ArtGallery.Domain.Enums;
using ArtGallery.Service.Interface;

namespace ArtGallery.Web.Extensions
{
    // Ownership checks for the website's pages that show one art lover's data (cart, favourites,
    // orders, tickets...). The id in the URL can be changed by anyone, so it must belong to the
    // logged-in account. The JSON API doesn't need this: it reads the user from the token.
    public static class OwnershipExtensions
    {
        // True for an admin, or for the art lover whose profile id this is
        public static bool CanAccessUser(this ClaimsPrincipal principal, IUserService userService, Guid? userId)
        {
            if (principal.IsInRole(nameof(Role.Admin)))
            {
                return true;
            }

            if (userId == null || !principal.IsInRole(nameof(Role.User)))
            {
                return false;
            }

            return userService.GetByEmail(principal.Identity?.Name)?.Id == userId;
        }

        // The id to list orders/tickets for: admins can pick any user (or everyone with null);
        // an art lover always gets their own, and null if they asked for someone else's
        public static Guid? ResolveListOwner(this ClaimsPrincipal principal, IUserService userService, Guid? requestedId, out bool allowed)
        {
            allowed = true;
            if (principal.IsInRole(nameof(Role.Admin)))
            {
                return requestedId;
            }

            var ownId = userService.GetByEmail(principal.Identity?.Name)?.Id;
            if (ownId == null || (requestedId != null && requestedId != ownId))
            {
                allowed = false;
                return null;
            }

            return ownId;
        }
    }
}
