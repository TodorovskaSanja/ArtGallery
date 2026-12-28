using ArtGallery.Domain.Enums;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArtGallery.Web.Controllers.Api
{
    // Base class for the JSON API (/api/...). Every endpoint requires a JWT bearer token
    // unless it is marked [AllowAnonymous]. Role checks use [Authorize(Roles = ...)] on top of this.
    // Errors are returned as ProblemDetails (application/problem+json).
    // No [Produces("application/json")] here: it would force that content type on every response,
    // also on errors, which must be sent as "application/problem+json" (RFC 9457).
    // JSON is the only output format anyway, so successful responses are still application/json.
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public abstract class ApiControllerBase : ControllerBase
    {
        protected const string AdminRole = nameof(Role.Admin);
        protected const string ArtistRole = nameof(Role.Artist);
        protected const string UserRole = nameof(Role.User);

        // Email (= user name) of the caller, or null when anonymous.
        protected string CurrentEmail => User.Identity?.IsAuthenticated == true ? User.Identity.Name : null;

        protected bool IsAdmin => User.IsInRole(AdminRole);

        protected bool IsCurrentEmail(string email) =>
            CurrentEmail != null && string.Equals(email, CurrentEmail, StringComparison.OrdinalIgnoreCase);

        // 403 for the API (Forbid() alone would redirect to the website's login page).
        protected ForbidResult ForbidApi() => Forbid(JwtBearerDefaults.AuthenticationScheme);

        // Error response in the standard ProblemDetails JSON format.
        protected ObjectResult ApiProblem(int statusCode, string title, string detail = null) =>
            Problem(detail: detail, statusCode: statusCode, title: title);
    }
}
