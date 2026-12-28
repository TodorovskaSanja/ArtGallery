# ArtGallery – testing a web app for an art gallery

**ArtGallery** is an ASP.NET Core web app for an art gallery. Artists present and sell their artworks and schedule events; art lovers browse, follow artists, keep favourites, buy artworks and buy event tickets; an admin approves events. The app has a website (MVC + Razor) and a JSON REST API (`/api`, JWT login).

This repository contains the app and its tests:

| Folder | Contents |
|---|---|
| [`ArtGallery/`](ArtGallery) | the app (source code): `ArtGallery.Domain`, `ArtGallery.Repository`, `ArtGallery.Service`, `ArtGallery.Web` |
| [`ArtGallery.Tests/`](ArtGallery.Tests) | the tests: unit, integration, UI, API, performance and mutation testing – see its [README](ArtGallery.Tests/README.md) |

## Technologies

- **App:** .NET 10, ASP.NET Core MVC and Web API, Entity Framework Core, SQL Server (LocalDB), ASP.NET Core Identity, JWT, OpenAPI
- **Architecture:** four layers – Domain (models, DTOs), Repository (generic `IRepository<T>`), Service (business logic), Web (controllers, views, API)
- **Tests:** xUnit, Moq, WebApplicationFactory, Selenium WebDriver, Postman + Newman, Apache JMeter, Stryker.NET

## Running the app

Requirements: .NET 10 SDK and SQL Server LocalDB (installed with Visual Studio).

```powershell
cd ArtGallery
dotnet run --project ArtGallery.Web --launch-profile http
```

Or open `ArtGallery/ArtGallery.sln` in Rider / Visual Studio and run `ArtGallery.Web` with the `http` profile.

- The app runs at **http://localhost:5080**.
- On first start it creates the database `ArtGalleryDb` on LocalDB from the migrations, adds the roles and creates an admin account: **admin@gmail.com / Password1\*** (set in `appsettings.Development.json`).
- The API description is at http://localhost:5080/openapi/v1.json (Development only).
- The connection string is in `ArtGallery.Web/appsettings.json`. The JWT key there is for development only.

## Testing

| Type | Tools | Size |
|---|---|---|
| Unit | xUnit, Moq | 201 tests |
| Integration | WebApplicationFactory, SQL Server | 87 tests |
| UI (end-to-end) | Selenium WebDriver | 56 tests |
| API | Postman, Newman | 66 requests + 17 data-driven cases |
| Performance | Apache JMeter | 5 load profiles |
| Mutation | Stryker.NET | mutation score 99.14 % |

```powershell
cd ArtGallery.Tests
dotnet test                                              # unit + integration + UI tests
cd postman;  .\run-api-tests.ps1                         # API tests
cd jmeter;   .\run-performance-tests.ps1 -Profile load   # performance tests
cd mutation; .\run-mutation-tests.ps1                    # mutation testing
```

Stop the app before running the tests: they build and start their own copy with their own database. Requirements, options and details for each type of test are in [ArtGallery.Tests/README.md](ArtGallery.Tests/README.md).

The tests found and helped fix several bugs in the app, including a security issue (users could access other users' tickets, orders and carts) and slow database queries under load. They're listed at the end of the tests README.
