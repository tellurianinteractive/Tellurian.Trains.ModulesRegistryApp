# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

Blazor Server web application (production at https://moduleregistry.azurewebsites.net/) for managing model railway modules and module meetings for the FREMO community. Localised for English, German, Danish, Swedish and Norwegian.

## Solution Layout

The solution file is `Modules Registry App.slnx` (XML-based .slnx format — not .sln). Target framework, version and shared compiler settings live in `Directory.Build.props` at the repo root (currently `net11.0`, `Nullable=enable`, `ImplicitUsings=enable`, neutral language `en-150`).

Projects:
- `SourceCode/App` — Blazor Web App host (`AssemblyName=ModulesRegistry`, SDK `Microsoft.NET.Sdk.Web`): `App.razor` is the HTML document (rendered on the server per request, sets the culture cookie and the antiforgery token), `Routes.razor` the router; every page is static SSR (Migration step 3.7): no interactive render mode, circuits or SignalR, so forms are POSTs and filters GET forms, with small scripts in `wwwroot/js` for what needs the browser; `Pages/NotFound.razor` is the catch-all for unknown addresses. No Razor Pages or MVC. Contains `Pages/` (routable razor components, organised in feature subfolders), `Components/` (non-routable UI), `Endpoints/` (the app's own `/app` minimal APIs), `Security/` (cookie auth, `ApplicationClaimsTransformation`, security headers), `Content/Markdown/` (help texts, localised per-language via `.xx.md` suffix), `Resources/` (App.*.resx).
- `SourceCode/Data` — EF Core domain model + `ModulesDbContext` (partial class; `_ModulesDbContext.cs` holds `DbSet`s and config; each entity's fluent mapping is a `Map<Entity>()` extension in its own file, see "EF model" below). Its texts, also the validation messages, are in `SourceCode/Resources`.
- `SourceCode/Api` — The public API (`/api/...`) as minimal APIs: `MapPublicApi()`/`AddPublicApi()`, called by the app. API key filter on the group, `Data.Api` DTOs only, JSON in the `PublicApiJson` format (`ReferenceHandler.Preserve`, kept for external consumers). `GET /api/catalogue` is Module Draw's catalogue file (standards and end profiles, and with a `country` the meeting venues in it with their locality drawings, `ModuleCatalogueService`), in Module Draw's format rather than `PublicApiJson`, with an API key like the rest of the group and a CORS policy for Module Draw's origins (`ModuleDraw:Origins` in appsettings); its GUIDs are derived from the Registry's ids (`CatalogueIds`) and must never change. Writes are POST in the group, for the API key's user (`ApiKeyFilter` sets the request's user with the app's claims): today `POST /api/endprofiles/{id}/drawing` from Module Draw, for users who may manage end profiles (`MayManageEndProfiles`: global administrators and users given that right by a global administrator), and `POST /api/localities/{id}/drawing`, a meeting venue's locality drawing, for users who may edit the locality (`MayEditLocalityAsync`). Module Draw's module endpoints (decided 2026-12-05, `ModuleForDrawingService`) give only modules the API key's user may edit (`MayEditModuleAsync`), the lists in the default JSON format: `GET /api/modules/owners?query=&country=&scale=` (always the user, and the persons and groups owning modules the user may edit: groups the user is a data administrator of and their members, and for country and global administrators those in their country or anywhere; a global administrator must give a country or a query), `GET /api/modules?personId=|groupId=&scale=`, `GET /api/modules/{id}/drawing` (the drawing to change and upload again; a module without one gives a module file to draw it in, `ModuleDrawings.ToEdit`; modules are only ever created in the Registry, never through the API), `GET /api/modules/{id}/autodraw` (Module Draw's `AutoDrawParameters`, end profiles by `CatalogueIds`), `GET /api/modules/{id}/skp` (the SketchUp drawing, for the conversion tool) and `POST /api/modules/{id}/drawing` (409 when not newer). Module Draw's layout endpoints (decided 2026-12-12, `LayoutForDrawingService`) are for any API key's user: `GET /api/layouts?country=&scale=` (layouts with at least one registered module, from when registration opens until the meeting has ended; internal meetings only for the group's members and the participants) and `GET /api/layouts/{id}/modules` (every registered module as a module file, also those without a drawing, then with its auto-draw parameters; a station is called as in the layout). A station's tracks are written into its primary module's drawing, as the operation location's tracks, at every download and upload (`StationExtensionsForDrawings`), matched by designation; which drawn segments are part of a track is said only in Module Draw (`stationTrackId`), so added tracks have none. A track can have several segments. The Registry's track length is written as an entered length (`isLengthEntered`), which Module Draw keeps instead of the one it works out. It is never shortened to the track's segments, also not on upload: Module Draw warns while it is longer than them. On upload a track with segments gives its length and through/stub, a speed limit the Registry lacks is taken, and tracks the station lacks are added; everything else about a track is the Registry's, and no track is ever removed. Every module drawing can be uploaded, whatever end profiles it has: a module's exits are those of its drawing. Exits are no longer shown or edited in the app (decided 2026-12-05); the `ModuleExit` table is only read (auto-draw parameters, MCP module search) until it is dropped. Both `/api` and `/mcp` block an IP address for a week after two calls without a valid API key (none or an invalid one) (`ApiCallerBlockService`, table `ApiCallerBlock` with only a hash of the address; never private, loopback or carrier-grade NAT addresses): the address then gets `403`, with or without a key. It also has the MCP server for AI assistants (`Api/Mcp`, `/mcp`, `AddRegistryMcpServer()`/`MapRegistryMcpServer()`): stateless Streamable HTTP, the API key in the `X-API-Key` header or as a bearer token (`Authorization: Bearer`, for clients that can only send that), never in the query string (`ApiKeyAuthenticationHandler`), a rate limit per API key and per IP address without a key (`McpRateLimiterPolicy`, `UseRateLimiter()` before authentication), **read-only tools with no personal data** (a test checks that every tool is read only, except `RegistryMcpServer.WritingTools`: today only `add_cargo_type`, which any signed-in user may call to add a cargo type after `CargoTypeAdditionService`'s checks: a name in all nine languages within fixed maximum lengths, no similar existing name, a known NHM code; added and refused ones are logged, `CargoLog`), returning records made for the tools (`CargoSummaryService`, `ContentSearchService`, `MeetingSummaryService`, `ModuleStandardSummaryService`, `ModuleSummaryService`, `StationSummaryService`; every station and module is shown, as any signed-in user sees them, whatever the visibility of the modules, and a module never with its owners, only their countries; meetings internal to the organiser are left out, and venues are only localities marked as meeting venues); public content pages are an allow list in `ContentSearchService`.
- `SourceCode/Resources` — All translations: `Strings.resx` (English, neutral) and `Strings.<lang>.resx`, used by Data, Services and App.
- `SourceCode/Data.Api` — Plain DTO contracts shared with API consumers (no dependencies).
- `SourceCode/Services` — Business logic in `Implementations/` (one `XxxService` class per aggregate, all registered as scoped in `App/Program.cs`). Scheduled tasks (cleanups, saving the counts of authentications) are `IScheduledTask`s in `Scheduling/`, registered as scoped and run by `ScheduledTaskRunner` from the background service `App/Scheduling/ScheduledTaskHost` in production only; when each last ran is in the table `ScheduledTaskRun`, since the app sleeps when idle (`System Design Documents/Logging.md`, *Scheduled tasks*). A task that deletes documents must know every reference to `Document` (`UnreferencedDocumentCleanupTask.References`, checked by a test). External meeting calendars are `IMeetingCalendar`s in `MeetingCalendars/` (one per site, today `FremoMeetingCalendar`), imported every night by `MeetingCalendarImportTask` through `MeetingImportService`; `Meeting.ExternalUid` keeps each calendar meeting in the Registry once, so a meeting save must keep it. A meeting's name is corrected on every save and import (`MeetingNameCorrection`, from `CorrectInput`): its city, venue, dates, year and scales are taken out, the scales into `Meeting.Scales`, which only country and global administrators edit in the form and is shown only for a meeting without layouts (`DisplayedScales`). FREMO's confirmed meetings are approved, tentative ones planned; the import raises a status to approved but never lowers it. A site that requires signing in takes its account from App Service settings. A module without a drawing can get one made from its measures and chosen end profiles (`ModuleDrawingCreationService`, page `Modules/{id}/CreateDrawing`, decided 2026-12-11) with Module Draw's own auto-draw from the GPL-3.0 package `Tellurian.Trains.Drawing.Model` (repository Tellurian.Trains.Drawing, same version as Module Draw), saved as an uploaded drawing; an uploaded or created drawing always gets the Registry's name, owners, prefix and number (`ModuleDrawings.WithRegistryData`), and an owning person without a FREMO prefix gets the drawing's. Uses `IDbContextFactory<ModulesDbContext>` — services create their own short-lived context per operation rather than taking an injected `DbContext`.
- `SourceCode/Database` — SQL Server database project (`Database.sqlproj`). Schema-as-code under `dbo/Tables`, `dbo/Views`, `dbo/Procedures`. **Entity Framework migrations are NOT used** — see "Database workflow" below.
- `TestCode/App.Tests`, `TestCode/Data.Tests`, `TestCode/Services.Tests`, `TestCode/Database.Tests` — MSTest v4 (`App.Tests` and `Database.Tests` use `MSTest.Sdk`). `Database.Tests` runs views, procedures and triggers against a real SQL Server: `TestDatabase` deploys the SQL project (DACPAC built in memory with DacFx from the `Build` items of `Database.sqlproj`) to a new database with a unique name, once per test run, and drops it afterwards. Tests derive from `DatabaseTest`: each seeds its data through `Transaction.CreateDbContext()` and runs commands through `Transaction.CreateCommand(...)` in one transaction that is rolled back after the test (identity values aren't, so don't compare generated ids). Without the connection string `IntegrationTestServer` the tests are inconclusive (Migration.md chapter H.4).

## Commands

Run these from the repo root. Paths contain a space, so quote the solution file.

```bash
# Build everything
dotnet build "Modules Registry App.slnx"

# Run all tests (per project — the solution includes Database.sqlproj which dotnet can't restore)
dotnet test --project TestCode/App.Tests/App.Tests.csproj
dotnet test --project TestCode/Services.Tests/Services.Tests.csproj
dotnet test --project TestCode/Data.Tests/Data.Tests.csproj
dotnet test --project TestCode/Database.Tests/Database.Tests.csproj

# Run a single test by name (MSTest filter syntax)
dotnet test --project TestCode/Services.Tests/Services.Tests.csproj --filter "FullyQualifiedName~MyTestClass.MyTestMethod"

# Run the app locally
dotnet run --project SourceCode/App/App.csproj
```

CI/CD is one workflow, `.github/workflows/build-and-deploy.yml` (the other workflow, `log-review.yml`, is the nightly log review, Migration.md chapter I.5). Its `build` job runs the same build and test commands on every push and pull request to `master`, on `ubuntu-latest`, so tests must not depend on Windows paths, the local time zone or file timestamps from the checkout.

Its `deploy` job: a push to `master` deploys to Azure only when `<Version>` in `Directory.Build.props` has no matching tag `v<Version>`; the workflow then creates the tag and a GitHub release. To release: step up the version, add its release notes section with the date (bullets for changes that affect users or security, otherwise `- Maintenance update.`), then push. Publishing from Visual Studio is not possible (basic authentication is turned off on the App Service); the release procedure is in `CONTRIBUTING.md`. Markdown content whose date matters must have a `<!-- LastModified: ... -->` first line, since a checkout resets file timestamps.

The `Database.sqlproj` project builds with MSBuild only (not `dotnet build`). Use Visual Studio or `msbuild SourceCode/Database/Database.sqlproj` to build/publish the schema.

## Local configuration & secrets

`UserSecretsId` is `ModulesRegistryDevelopmentSecrets` (set in `Directory.Build.props`, so every project shares it). Add at `%APPDATA%\Microsoft\UserSecrets\ModulesRegistryDevelopmentSecrets\secrets.json`:

```json
{
  "ConnectionStrings:TimetablePlanningDatabase": "Server=localhost\\mssqlserver01;Database=Tellurian.Trains.Database;Trusted_Connection=True;TrustServerCertificate=True",
  "TestUsername": "your account email",
  "TestPassword": "your account password",
  "ConnectionStrings:IntegrationTestServer": "Server=(localdb)\\ModulesRegistryTests;Integrated Security=true;TrustServerCertificate=True"
}
```

`IntegrationTestServer` is the server `Database.Tests` creates its databases on (no database name); create the LocalDB instance once with `SqlLocalDB create ModulesRegistryTests -s`. CI uses a SQL Server service container instead.

In production, the connection string and the `Brevo:*` mail settings come from the App Service's connection strings and app settings; Azure Key Vault is used only when the App Service setting `VaultUri` is set (`App/Program.cs`), and is being removed (2026-11-21). Logs and telemetry go to Application Insights only when the app setting `APPLICATIONINSIGHTS_CONNECTION_STRING` is set (`App/Diagnostics/ApplicationInsights.cs`); log levels and saved queries are in `System Design Documents/Logging.md`. The app runs on a Linux App Service, B1 plan with Always On (since 2026-12-06, paid from the subscription's credit); everything else must stay on free tiers, so check the cost of any change in Azure first. It runs from the deployed zip (app setting `WEBSITE_RUN_FROM_PACKAGE=1`, since 2026-12-06): `wwwroot` is read only, so the app must never write to its own folder. B1 has neither deployment slots nor custom error pages, so while the app restarts the service worker shows `offline.html` to returning visitors. Linux file names are case sensitive, app setting names use `__` instead of `:` (`Brevo__Password`), and the app setting `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` makes the app see the caller's scheme and IP address behind the App Service proxy (the API blocking and the rate limits depend on it). `DefaultUser` is registered as a singleton — populated from `TestUsername`/`TestPassword` in development, empty in production.

## Database workflow (important)

There are no EF migrations. The domain classes in `SourceCode/Data` and the SQL `CREATE TABLE` files under `SourceCode/Database/dbo/Tables` must be kept consistent **by hand**. When renaming/adding a column or property:

1. Change both the C# property (with its mapping) and the SQL table definition to match. `DatabaseSchemaTests` (Data.Tests) fails when they differ.
2. Publish the database project (via Visual Studio SQL tooling) — this will cause runtime errors for the affected table until the app is also redeployed.
3. Deploy the app so model and schema match again.

Make changes in small steps (one column/table at a time). Triggers exist only to override cascade-delete behaviour. See `System Design Documents/Overview.md` for the full rationale.

### EF model (Migration.md stage 4: 4.1 now, migrations deferred until the schema tools are compared)

Follow the global `efcore` skill. Project specifics:

- Every entity has its fluent mapping in one `Map<Entity>()` extension in its own file (`Data/Region.cs` is the template); `OnModelCreating` only calls them, in alphabetical order. When changing one, keep **every** `HasMaxLength`, `IsRequired`, index, trigger and `OnDelete`: the model describes the tables exactly as the SQL project does (step 4.1), and `DatabaseSchemaTests` compares the two.
- Mapping rules that keep behaviour unchanged: a column default is `HasDatabaseDefault(sql)` (EF still writes the value on insert); a column the app doesn't use is a shadow property; a foreign key whose children a cascade trigger deletes is `ClientCascade` (NO ACTION in the database); indexes are declared explicitly with their names (EF's foreign key index convention is removed).
- The database default collation is `Finnish_Swedish_CI_AS` (annotation in `OnModelCreating`). SQLite tests won't reproduce its sorting or case-insensitivity.
- Entities are legacy scaffolded (`#nullable disable`, `partial`, `virtual`). Keep that style per entity until it is modernised on purpose.
- `SkipUnchangedValuesInterceptor` (`Data/ChangeTracking`) drops modified marks whose value didn't change, so **an entity attached and forced to `Modified` is not saved**. To update: load the entity, then change it or use `CurrentValues.SetValues`.
- `ChangeLogInterceptor` writes a `ChangeLog` row (entity, key, operation, changed property names, user id) for every save through the change tracker. The context factory is **scoped** for this (the user comes from `ICurrentUser`); don't inject it into singletons. Writes that bypass the change tracker (`ExecuteUpdate`/`ExecuteDelete`, raw SQL, stored procedures, triggers) aren't logged, so write through the change tracker; today only the `AddGenerated*Waybills` procedures and the triggers bypass it (until Migration stage 5).
- Form models go in `App/Forms/<Aggregate>/` (Migration.md chapter C.4), not in the Data project.

## Localisation

Three parallel mechanisms; know which to touch:
- **Short strings / labels / validation messages** → `.resx` files. Master is the no-suffix file (`Strings.resx`); translations are `Strings.<lang>.resx`. Copy the master, rename with the two-letter code, translate, **preserve placeholders like `{0}`**. **One set for the whole app** (since Migration step 2B.2): `SourceCode/Resources/Strings*.resx`, read through `IStringLocalizer<Strings>` (App) or the class `ModulesRegistry.Resources.Strings`, generated by MSBuild at build time (no `Designer.cs`). Keys are unique; if a key is needed with another meaning (context, gender), add a new key instead of changing the text. Enum values and waybill labels are looked up by name (`EnumExtensions`, `GetLocalizedString`, `DualLanguageText`), so don't rename those keys. Look such keys up with `AppTexts.Find`/`AppTexts.Translated` (Tellurian.Localization's RESX provider), not with `ResourceManager`. The languages and their tiers are defined once, in `Services/Localization/AppLanguages`.
- **Long-form help / articles** → Markdown under `App/Content/Markdown/` (and `Markdown/Articles/`, `Markdown/Help/`). Same pattern: `About.md` is the master, `About.sv.md` is the Swedish translation. The `ContentService` + `ContentView` component load these by current culture.
- **Per-row multilingual content** (e.g. cargo / NHM names) → dedicated columns per language on the table itself. Extension methods in `Data/Extensions` select the correct column for the current culture.

- **Status pages** (`App/StatusPages/error.html`, and `App/wwwroot/offline.html`, which the service worker `wwwroot/service-worker.js` shows when the server can't be reached or answers with Azure's own page) → all languages in the same self-contained HTML file, since they must work when the app (or its content loading) doesn't. Add a `<section data-lang="xx">` and the code to the script's `supported` list when a language becomes fully supported; a test checks this.

**Do not translate `Content/Markdown/TermsOfUse.md`.** Fully-supported UI languages are defined by `LanguageExtensions.FullySupportedLanguages` (en, de, da, sv, nb). The languages with cargo names (nl, pl, it, fr, `AppLanguages.WithCargoNames`) are partially supported: they have partial resource translations (the texts for printing waybills), and so has hu.

Markdown files referenced from razor components generally need `<CopyToOutputDirectory>Always</CopyToOutputDirectory>` in `App.csproj` — there are hundreds of entries already; follow the existing pattern when adding new content files.

## Conventions

- `.editorconfig` at repo root sets C# style. `dotnet_style_namespace_match_folder = true` is enforced. CRLF line endings, 4-space indents, no final newline.
- Prefer **Tellurian.Utilities** extensions (`HasValue`, `IsEmpty`, `OrEmpty`, `ToItems`, `IsAnyOf`, `EqualsCaseInsensitive`, `IsEmailAddress`, `Truncated`, `WordWrapped`, `WithInitialCapital`, `ToPeriodText`, `ToDateText`, `TextColor`, `HexColor`, `HtmlFromMarkdown`, `ItemsPerPage`, ...; global usings in Data, Services, App and the test projects) over raw code and over helpers of our own; don't add duplicates. **Not inside EF Core queries:** extension properties don't compile there (CS9296), and extension methods throw "could not be translated" outside the final `Select`; keep raw translatable code (`string.IsNullOrWhiteSpace`, `ToLower() ==`, `Contains`, `??`). Since 2.0 it also has the input corrections the app uses (`Tellurian.Utilities.Text`: since 2.2 one declarative `Corrected(TextCase, TextCleanup)` per field in `EntityCorrectionExtensions`, `AsEmailAddresses`, `AsMacAddress`, number ranges; casing rules that depend on the language of a country, such as a station signature, are declared per language as `Casings` in `AppLanguages`, keyed by `TextKinds`) and `OrNullIfEmpty`, `OrNullIfZero`, `NormalizedHexColor`, `IsKnownColor`. Raw code is replaced gradually, when a file is changed anyway.
- Services are scoped and registered individually in `App/Program.cs` — when adding a new `XxxService`, add the corresponding `AddScoped` line there.
- Prefer `IDbContextFactory<ModulesDbContext>.CreateDbContextAsync()` over injecting `ModulesDbContext` directly (the factory is what's registered).
- Front-end is Blazor Server with plain Bootstrap and FontAwesome (served from `wwwroot/css`), our own `App*` components, no Blazored packages (removed in Migration stages 1 and 3); forms are static SSR form models with DataAnnotations (`App/Forms`) and `Microsoft.AspNetCore.Components.QuickGrid`. No JS frameworks.
- Authorisation policies are centralised in `App/Security/AuthorizationPolicyDefinitions.cs` and wired via `AddAuthorizationPolicies()`.
- HTTP endpoints: `/api/...` is the **public API** for other systems (minimal APIs in `SourceCode/Api`, mapped by `PublicApi.MapPublicApi()`; `ApiKeyFilter` on the group requires an API key in the `X-API-Key` header or `apiKey` query parameter; external users depend on the JSON format, so change it only as a new version). `/app/...` is for the **app's own browser calls** (`App/Endpoints`, mapped in `AppEndpoints.MapAppEndpoints()`): sign-in cookie with the `User` policy for the whole group, **GET only (read only)**, and each endpoint returns only what the user may see. A test checks that all `/app` endpoints are GET.
- Release notes in `RELEASENOTES.md` are English only, with very short texts. **Every release gets a section** (`## Release <Version>` and `Released <yyyy-MM-dd>`), but **only changes that affect the users or the app's security get a bullet**; internal changes (refactoring, tests, CI, documentation, invisible fixes) don't. A release with only internal changes gets the single bullet `- Maintenance update.`

## Running the UI

Starting the app requires the SQL Server database (local copy or dev access to production). UI changes should be verified in a browser — type checking and unit tests do not catch Blazor rendering regressions.

## Local NuGet Development

This repo consumes `Tellurian.Localization` and `Tellurian.Utilities`, which may come from the local feed `C:\NuGets` during development. When iterating on those libraries locally (repos `Tellurian/Tellurian.Localization` and `Tellurian/Tellurian.Utilities`), bump this repo's `<PackageReference Version="..." />` (Localization: `Resources.csproj` and `Services.csproj`; Utilities: `Data.csproj`) to the library's local patch version. CI will reject any local-only version with NU1101: the library must be published to nuget.org before the app can ship with its changes.

Full workflow: user-level `local-nuget-development` skill.

## Code Review

Reviews and the definition of done follow the user-level `tellurian-review` skill, the strict baseline common to all Tellurian.Trains repos. Rules in this file add to it; where they contradict it, raise the conflict.
