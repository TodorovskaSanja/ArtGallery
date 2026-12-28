using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Session;

namespace ArtGallery.UnitTests.Helpers
{
    public static class ControllerTestHelper
    {
        public static ClaimsPrincipal Anonymous() => new(new ClaimsIdentity());

        // a logged-in caller with the given email and roles
        public static ClaimsPrincipal UserWith(string email, params string[] roles)
        {
            var claims = new List<Claim> { new(ClaimTypes.Name, email) };
            claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
            return new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
        }

        // gives a controller an HttpContext with the user, an in-memory session and TempData,
        // plus a ProblemDetailsFactory so Problem() / ValidationProblem() work without the full app.

        public static TestSession Setup(ControllerBase controller, ClaimsPrincipal user = null)
        {
            var session = new TestSession();
            var httpContext = new DefaultHttpContext { User = user ?? Anonymous() };
            httpContext.Features.Set<ISessionFeature>(new SessionFeature { Session = session });

            controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
            controller.ProblemDetailsFactory = new TestProblemDetailsFactory();

            if (controller is Controller mvcController)
            {
                mvcController.TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());
            }

            return session;
        }

        // status code of a result
        public static int? StatusOf(IActionResult result) => result switch
        {
            ObjectResult objectResult => objectResult.StatusCode,
            StatusCodeResult statusCodeResult => statusCodeResult.StatusCode,
            _ => null
        };

        public static int? StatusOf<T>(ActionResult<T> result) => StatusOf(result.Result);
    }

    // minimal ProblemDetailsFactory for unit tests
    public class TestProblemDetailsFactory : ProblemDetailsFactory
    {
        public override ProblemDetails CreateProblemDetails(
            HttpContext httpContext, int? statusCode = null, string title = null,
            string type = null, string detail = null, string instance = null)
        {
            return new ProblemDetails
            {
                Status = statusCode ?? 500,
                Title = title,
                Type = type,
                Detail = detail,
                Instance = instance
            };
        }

        public override ValidationProblemDetails CreateValidationProblemDetails(
            HttpContext httpContext, ModelStateDictionary modelStateDictionary, int? statusCode = null,
            string title = null, string type = null, string detail = null, string instance = null)
        {
            return new ValidationProblemDetails(modelStateDictionary)
            {
                Status = statusCode ?? 400,
                Title = title,
                Type = type,
                Detail = detail,
                Instance = instance
            };
        }
    }

    // in-memory ISession
    public class TestSession : ISession
    {
        private readonly Dictionary<string, byte[]> _store = new();

        public bool IsAvailable => true;
        public string Id => "test-session";
        public IEnumerable<string> Keys => _store.Keys;

        public void Clear() => _store.Clear();
        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Remove(string key) => _store.Remove(key);
        public void Set(string key, byte[] value) => _store[key] = value;
        public bool TryGetValue(string key, out byte[] value) => _store.TryGetValue(key, out value);
    }
}
