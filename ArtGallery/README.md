# ArtGallery (Gallart)

ASP.NET Core MVC rewrite of the old `ArtGalleryApp` (ASP.NET MVC 5 / .NET Framework), split into four layers.

```
ArtGallery.sln
├── ArtGallery.Domain       Entities (Artist, Artwork, Event, Order, OrderArtwork, Ticket, User),
│                           ApplicationUser (Identity), enums, constants, DTOs for the JSON API
├── ArtGallery.Repository   ApplicationDbContext (EF Core + Identity), generic IRepository<T> / Repository<T>
├── ArtGallery.Service      Business logic: IArtistService, IArtworkService, IEventService,
│                           IUserService, IOrderService, ITicketService (+ implementations)
└── ArtGallery.Web          MVC controllers + Razor views, JSON API (Controllers/Api), JWT auth (Auth),
                            wwwroot (Content/Images, Scripts), Program.cs
```

Dependencies only point "down": Web → Service → Repository → Domain.
Controllers never touch the DbContext; they call services, which use repositories.

## Requirements

- .NET 10 SDK (Visual Studio 2026 or JetBrains Rider 2025.3+)
- SQL Server LocalDB (installed with Visual Studio) or any SQL Server instance

> To use an older SDK, change `TargetFramework` and `AspNetPackageVersion` in `Directory.Build.props`
> (for example `net8.0` and `8.0.*`).

## Getting started

1. Check the connection string in `ArtGallery.Web/appsettings.json`
   (default: LocalDB, database `ArtGalleryDb`).
2. Create the first migration (recommended):

   ```bash
   dotnet tool install --global dotnet-ef      # once
   dotnet ef migrations add InitialCreate --project ArtGallery.Repository --startup-project ArtGallery.Web
   ```

   Or from the Visual Studio Package Manager Console, with **ArtGallery.Repository** selected as the default project:

   ```
   Add-Migration InitialCreate
   ```

3. Run `ArtGallery.Web`. On startup the app applies migrations (or, if there are none yet,
   creates the schema directly) and creates the `Admin`, `Artist` and `User` roles.

## JSON API

The same app also serves a JSON API under `/api`, built on the same services as the website.
It uses **JWT bearer tokens** instead of the login cookie.

| Area | Endpoints | Who |
|---|---|---|
| Auth | `POST /api/auth/login`, `POST /api/auth/register`, `GET /api/auth/me` | anyone / any token |
| Artworks | `GET /api/artworks[?category=&status=&search=]`, `GET /api/artworks/{id}` | anyone |
| | `POST /api/artworks`, `PUT /api/artworks/{id}`, `POST /api/artworks/{id}/sell` | Artist (own artworks) |
| | `DELETE /api/artworks/{id}` | Admin, Artist (own) |
| Artists | `GET /api/artists`, `GET /api/artists/{id}`, `/{id}/artworks`, `/{id}/events` | anyone |
| | `PUT /api/artists/{id}` | Artist (own profile) |
| | `DELETE /api/artists/{id}` | Admin, Artist (own) |
| Events | `GET /api/events[?status=]`, `GET /api/events/{id}` | anyone (pending/rejected: owner and admins only) |
| | `POST /api/events`, `PUT /api/events/{id}` | Artist (own events) |
| | `DELETE /api/events/{id}` | Admin, Artist (own) |
| | `GET /api/events/pending`, `POST /api/events/{id}/approve`, `POST /api/events/{id}/reject` | Admin |
| Me | `GET/PUT/DELETE /api/me`, `GET /api/me/cart`, `POST/DELETE /api/me/cart/{artworkId}`, `POST /api/me/checkout` | User |
| | `GET /api/me/favorites`, `POST/DELETE /api/me/favorites/{artworkId}` | User |
| | `GET /api/me/following`, `POST/DELETE /api/me/following/{artistId}` | User |
| Orders | `GET /api/orders`, `GET /api/orders/{id}` | Admin (all), User (own) |
| | `DELETE /api/orders/{id}` | Admin |
| Tickets | `GET /api/tickets`, `GET /api/tickets/{id}`, `DELETE /api/tickets/{id}` | Admin (all), User (own) |
| | `POST /api/tickets` | User |
| Users | `GET /api/users`, `GET /api/users/{id}`, `DELETE /api/users/{id}` | Admin |

Status codes: `200` OK, `201` created, `204` done (no body), `400` invalid input, `401` no/invalid token,
`403` wrong role or not your resource, `404` not found, `409` not allowed in the current state
(e.g. approving an event that isn't pending, changing a purchased artwork).

> The JWT key in `appsettings.json` is for development only. For anything public, set your own key
> (at least 32 characters) via user secrets or an environment variable (`Jwt__Key`).

## Tests

The tests are kept separate from the app, in the **`ArtGallery.Tests`** folder next to this one
(`..\ArtGallery.Tests`, with its own `ArtGallery.Tests.sln`).
See the README there.
