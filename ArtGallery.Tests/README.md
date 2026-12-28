# ArtGallery.Tests

Tests for the **ArtGallery** web app (ASP.NET Core MVC + JSON API). The app lives in its own folder; this folder only contains the tests.

```
ArtGallery.Tests\
├── ArtGallery.Tests.sln          test solution (includes the app projects, read-only)
├── ArtGallery.UnitTests\         unit tests: xUnit + Moq
├── ArtGallery.IntegrationTests\  integration tests: WebApplicationFactory + SQL Server
├── ArtGallery.UITests\           UI tests: Selenium (Page Object Model)
├── postman\                      API tests: Postman collections + Newman script
├── jmeter\                       performance tests: JMeter plan + script
└── mutation\                     mutation testing: Stryker.NET config + script
```

> Keep this folder **next to** the `ArtGallery` folder: the test projects reference the app with relative paths.

## Requirements

- .NET 10 SDK and SQL Server LocalDB
- UI tests: Google Chrome (or Edge / Firefox)
- API tests: Node.js + `npm install -g newman newman-reporter-htmlextra`
- Performance tests: Java 17+ and Apache JMeter 5.6+ (`JMETER_HOME` or `bin` on the PATH)

**Stop the app in Rider before running** the integration, UI, API or performance tests, otherwise the build can't overwrite `ArtGallery.Web.exe`.

## Running the tests

```powershell
cd ArtGallery.Tests
dotnet test                                              # unit + integration + UI
dotnet test ArtGallery.UnitTests                         # only one project
dotnet test ArtGallery.UITests --filter "FullyQualifiedName~TicketTests"   # one class
cd postman;  .\run-api-tests.ps1                         # API tests
cd jmeter;   .\run-performance-tests.ps1 -Profile load   # performance tests
cd mutation; .\run-mutation-tests.ps1                    # mutation testing
```

Every type of test uses **its own new database**, never the development database `ArtGalleryDb`, and every test creates its own data with unique names, so the results don't depend on what's already in a database.

## Unit tests (xUnit + Moq) – 201 tests

The services and controllers tested in isolation, with no database or running app. `Helpers/RepositoryMock` backs `IRepository<T>` with an in-memory list, so the services' real logic runs. `Helpers/ControllerTestHelper` gives controllers a logged-in user, a session and TempData.

- `Services/`: business rules (prices, shipping, cart, checkout, event approval and expiry, following, filter)
- `Web/Api/`: API status codes, roles and ownership
- `Web/Mvc/`: MVC controllers; `OwnershipTests` checks that someone else's tickets, orders, cart and profile give 404

Code coverage: `dotnet test ArtGallery.UnitTests --collect:"XPlat Code Coverage"`

## Integration tests (WebApplicationFactory) – 87 tests

The **real app** with a **real SQL Server database**, through real HTTP requests: controllers → services → repository → EF Core → SQL Server. `WebApplicationFactory` starts the app in memory, so nothing needs to be running.

- Each run creates `ArtGalleryDb_IntegrationTests_<guid>` from the migrations (with a test admin, `admin@gmail.com` / `Password1*`) and deletes it at the end. A leftover database from a stopped run can be deleted in SQL Server Object Explorer.
- Covers the repository and services on SQL Server, registration and login, authorization (401/403), artworks, the purchase flow, the event flow and the website's pages.
- Another SQL Server: set `ARTGALLERY_TEST_SQLSERVER` (e.g. `localhost,1433;User Id=sa;Password=...`).

## API tests (Postman + Newman)

Black-box tests of the running API in `postman/`:

- `ArtGallery.postman_collection.json`: 66 requests in 9 folders (auth, artworks, artists, events, cart and checkout, orders, tickets, admin, cleanup) with 113 checks, including JSON schemas, server-calculated totals, 401/403 and ProblemDetails errors.
- `ArtGallery.validation.postman_collection.json` + `data/registration-cases.json`: **data-driven** registration tests, one request run for 17 rows of valid and invalid input.
- Independent of the database state: every run uses a unique `runId` in its emails and names, reuses the ids it saved, never counts list items, and deletes its data in "9. Cleanup".

`run-api-tests.ps1` creates the database `ArtGalleryDb_ApiTests`, starts the app on port 5090 (environment `Testing`), runs both collections with Newman and stops the app. Reports go to `postman/results/`.

**In the Postman app:** start the app yourself, import the collections and `environments/Local` (port 5080), select it and use **Run collection**. Run the data-driven collection with Newman (the free Postman plan limits data files):

```powershell
newman run ArtGallery.validation.postman_collection.json -e environments\Local.postman_environment.json -d data\registration-cases.json -r "cli,htmlextra"
```

## UI tests (Selenium) – 56 tests

End-to-end tests in a real browser. The project starts the app itself on a real port with its own database (`ArtGalleryDb_UiTests_<guid>`), and Selenium Manager downloads the browser driver.

- **Page Object Model:** one class per page in `Pages/`, so the tests in `Tests/` contain no selectors.
- Test data is created through the API (`ApiSeeder`); the browser is used only for the part being tested. Explicit waits, no `Thread.Sleep`.
- Covers navigation, login and registration, artworks (add, edit, delete, sell, filter), cart and checkout, favourites, profiles and following, passwords, events and tickets. Admin pages are not covered.
- Options: `ARTGALLERY_UI_HEADLESS=true` shows the browser window (by default the tests run without one), `ARTGALLERY_UI_BROWSER=edge` or `firefox`, `ARTGALLERY_UI_BASEURL=http://localhost:5080` to test an app you started yourself.
- A screenshot of every test's last page is saved in `bin/Debug/net10.0/screenshots/`.

## Performance tests (Apache JMeter)

`ArtGallery.jmx` simulates three groups of users at once: website visitors, API readers and shoppers (log in → new artwork for sale → cart → checkout → my orders). It uses 1–2 s think time, status and JSON assertions, and an SLA of 2000 ms per response. `run-performance-tests.ps1` starts the app in Release mode with the database `ArtGalleryDb_PerfTests` on port 5091, runs JMeter from the command line and opens the HTML report from `jmeter/results/`.

| Profile | Users (web + API + shoppers) | Duration |
|---|---|---|
| `smoke` | 2 + 2 + 1 | 1 min |
| `load` | 20 + 20 + 10 | 5 min |
| `stress` | 80 + 80 + 40 | 5 min |
| `spike` | 60 + 60 + 30, started in 5 s | 2 min |
| `soak` | 20 + 20 + 10 | 30 min |

The profiles are defined at the top of the script. Options: `-MaxResponseMs 1000`, `-UseRunningApp -Port 5080`, `-KeepDatabase`.

The first `load` run had 14.88 % errors and responses up to 25 s. After split queries, a count projection for the artist list and lighter queries, the result was 0.23 % errors and 61 ms on average.

## Mutation testing (Stryker.NET)

Checks the quality of the **unit tests**: Stryker makes small changes to the service layer (e.g. `+` → `-`, `!=` → `==`) and runs the unit tests against each one. A test failing means the change was noticed (*killed*); all tests passing means it *survived*. The script installs Stryker if needed and opens the HTML report from `mutation/results/`. `-Target Web` or `-Target Domain` mutates other layers.

The score went from **80.17 %** to **99.14 %** after 20 new and 8 stronger unit tests, marked "Added after mutation testing" with a `// Kills:` comment. The 2 remaining mutants can't be told apart by a test: an exception message that no one reads, and `<=` vs `<` against `DateTime.Now`.

## Bugs found by the tests (all fixed)

| Bug | Found by |
|---|---|
| Any logged-in user could open or change someone else's tickets, orders, cart, profile and checkout (the website trusted the id in the URL) | Selenium → fixed with `OwnershipExtensions`, covered by `OwnershipTests` |
| Slow queries under load (up to 25 s, 14.88 % errors) | JMeter |
| "Sell artwork" did nothing (`var id = @Model.Id;` is invalid JavaScript with Guids) | Selenium |
| No way to cancel a ticket from the UI | Selenium |
| Invalid HTML in "My orders", "Free entry" didn't reset the price, removing a favourite didn't remove its card | Selenium |
| API errors were `application/json` instead of `application/problem+json` | integration tests |
| Weak unit tests (27 surviving mutants) | Stryker.NET |
