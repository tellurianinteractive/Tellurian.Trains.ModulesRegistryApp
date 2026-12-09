# Migration

Things to address when modernising dependencies and moving to .NET 11. Tick items off as they are done. A chapter checklist item that a roadmap step replaced or made unnecessary is marked *(replaced)* or *(not needed)*, so the open boxes are the real remaining work.

Current state (2026-11-24): `net11.0` (published self-contained for win-x86; since 2026-12-06 framework-dependent for a Linux App Service, B1 with Always On), Blazor Web App with every page static SSR (no circuits, no SignalR, since 1.16.0), release 1.18.1. The EF model describes the schema exactly (step 4.1, checked by `DatabaseSchemaTests`); the SQL Server schema is still maintained in `Database.sqlproj` (DACPAC) with no EF migrations.

**Remaining work (2026-11-24):**
- Stage 5: publish 5.3, then 5.4–5.8 (5.9 any time).
- C.6: server-side sessions and a stricter CSP.
- B.1: read the ASP.NET Core 11 migration guide and breaking changes.
- Optional: the reflection test for forgotten form mappings (C.4).
- **Set aside for a later evaluation:** EF Core migrations (4.2, 4.3, D.3 phase B) and PostgreSQL (stage 6, D.3 phase C).

Chapters A–D describe **what** needs to be done and why. **The roadmap below describes the order:** small steps, each verified, tested and deployed before the next one starts. Roadmap steps are numbered by stage (1.1, 2B.3, 5.0); the chapters after the roadmap are lettered (A–J), so a step number never names a chapter.

---

## Roadmap: small, deployable steps

### Rules for each step
- **One step = one release.** Each step is small enough to review, test and roll back on its own.
- **Definition of done** before the next step:
  1. `dotnet build` and all test projects green, with **new tests** for what the step changes.
  2. Manual check in the browser of the affected pages (UI changes aren't caught by tests).
  3. A section in `RELEASENOTES.md` with the release date, with bullets **only for changes that affect the users or the app's security**. A release with only internal changes gets the bullet `- Maintenance update.`
  4. Deployed to production and **observed** for a while (logs, errors, user feedback) without problems.
- **Rollback must be possible** by redeploying the previous version. So database objects are never removed in the same release as the code stops using them; they're removed in the following release.
- **No behaviour changes mixed with refactoring.** A step either changes structure (same behaviour) or changes behaviour, never both.
- Tick off each step here when it's deployed, and adjust the coming steps based on what was learned.
- **Version numbers** (decided 2026-11-14): stages 1–2C are released as 1.14.x. The first release of stage 3 (server-side rendering) steps up to **1.15.0**, and its following releases are 1.15.x. The full SSR implementation (end of stage 3) was released as **1.16.0** (2026-11-21); **2.0.0** comes only when more is in.

### Stage 1: dependency hygiene (still .NET 10)
| # | Step | Verification | Chapter |
|---|---|---|---|
| 1.1 ✅ | Update to the latest 10.0.x patches and third-party minor versions, `Microsoft.Azure.SignalR` 1.33.1, fix the transitive vulnerabilities, remove the unused Blazorise packages | `dotnet list package --vulnerable/--deprecated` clean (except Blazored), smoke test of all main pages | A.4, A.6, A.7 |
| 1.2 ✅ | Create `TestCode/App.Tests`. Our own notification service and component replace Blazored.Toast. | Unit tests for the service, success/error messages shown on save in the browser | A.1 |
| 1.3 ✅ | Merge `AddMember` into `AppSearchPerson`, then our own person search with a search endpoint replaces Blazored.Typeahead | Endpoint tests (authorisation, minimum length, result limit), keyboard selection in the browser | A.2 |

Step 1.1 was deployed as release 1.13.4 (2026-11-12). Stage 1B done 2026-11-12: 1.13.5 (Terms of Use date) from Visual Studio, 1.13.6 (UIC page fix) as the first release deployed by the workflow. Steps 1.2 and 1.3 done 2026-11-12 (1.13.7–1.13.9): **Stage 1 complete**; Blazored.Toast and Blazored.Typeahead are gone.

### Stage 1B: automated build and deployment (GitHub Actions)
Today the app is published by hand from Visual Studio (Web Deploy profile). The goal: **a push to `master` that steps up `<Version>` in `Directory.Build.props` builds, tests and publishes the app to Azure**. Every other push only builds and tests. Do this stage before 1.2, so the remaining steps are deployed by the pipeline.

| # | Step | Verification | Chapter |
|---|---|---|---|
| 1B.1 ✅ | CI workflow (now the `build` job in `.github/workflows/build-and-deploy.yml`): on push and pull request, restore, build and test the App, Data, Services and test projects one by one (not the `.slnx`, since `Database.sqlproj` can't be built by `dotnet`). Fix `ContentServiceTests.ReadsMaxDate`, which depends on the file's timestamp on disk and always fails on a fresh checkout. | The workflow runs green on GitHub, and a deliberately failing test turns it red | F.1 |
| 1B.2 ✅ | Explicit last modified time for Markdown content: a first line `<!-- LastModified: 2026-01-09T10:25:31Z -->` takes precedence over the file timestamp, and is removed before rendering. Added to `TermsOfUse.md`. **Released from Visual Studio as before**, since a deploy from a fresh checkout would otherwise move the Terms of Use date to the deploy time and force every user to accept the terms again. | Unit tests, including a guard test that `TermsOfUse.md` gives 2026-01-09 10:25:31 UTC whatever its file timestamp. In production: the Terms of Use page still shows 2026-01-09 10:25, and signed-in users aren't asked to accept again. | F.2 |
| 1B.3 ✅ | Deploy job in the same workflow, `.github/workflows/build-and-deploy.yml` (one workflow: the build output that was tested is the one deployed): on push to `master`, read `<Version>`. If the tag `v<Version>` doesn't exist yet: build, test, `dotnet publish -c Release`, deploy to the `ModuleRegistry` App Service with OIDC login, then create the tag and a GitHub release with that version's release notes, if it has any. | A push without a version change doesn't deploy. The Terms of Use date is unchanged after the first deploy. The next real release (1.2) is deployed by the workflow, and the tag and GitHub release appear. | F.2 |
| 1B.4 ✅ | Remove the Web Deploy publish profile from the repo and turn off basic authentication (SCM and FTP) on the App Service. (The profile was never in git, `*.pubxml` is ignored; only local copies remain and no longer work.) Also FTP turned off (`ftpsState: Disabled`). Document the release procedure in `CONTRIBUTING.md`. | Publishing from Visual Studio no longer works; the workflow still does | F.2 |

The database (DACPAC) is still published by hand. It moves into the pipeline in stage 4 (migration bundle).

### Stage 2: .NET 11, with no behaviour change
| # | Step | Verification | Chapter |
|---|---|---|---|
| 2.1 ✅ | `net11.0` + 11.0.x packages + Swashbuckle/OpenAPI 3.x, nothing else. Check that Blazored.FluentValidation and Blazored.LocalStorage still work on .NET 11; if not, replace them earlier. | All tests green, OpenAPI document and Swagger UI work, smoke test, App Service runtime updated | B.1, B.4 |
| 2.1B ✅ | Public API as minimal APIs in a separate class library `SourceCode/Api` (`MapPublicApi()`), still hosted by the app: route group `/api` with the API key as a group filter, `TypedResults` with `Data.Api` DTOs only (a DTO for `LayoutVehicle`). Remove `AddControllers`/`MapControllers` and the MVC JSON options. **Decide the JSON format first** (see chapter B.5). | Tests that compare each endpoint's JSON before and after; the OpenAPI document test; API key tests (401 without, 200 with) | B.5 |
| 2.1C ✅ | Public API behaviour changes for external consumers: (a) remove `/api/layouts/{id}/vehicles`, which has returned `500` since 1.11.9 and isn't supported yet (no release note, hardly used); (b) an empty result returns `200` with an empty list instead of `404 Not Found` (release note bullet) | Removed endpoint gives `404` with a key and is gone from the OpenAPI document; endpoint tests for empty results | B.5 |
| 2.2A ✅ | **Security, before 2.2:** the login posts a form to `POST /login` (antiforgery-protected) instead of a link with the username and password in the query string. `GET /login` only redirects to the start page. The `Login` Razor Page is removed. | Endpoint tests (form signs in, no token gives 400, credentials in the URL don't sign in, return URL always local); login and logout in the browser | B.2 |
| 2.2B ✅ | **Security, before 2.2:** document downloads (`/Documents/{id}`) require the `User` policy (signed in with the cookie; an API key gives no access). Before, anyone could download any document by its id. Minimal endpoint replaces the `Document` Razor Page; visitors who aren't signed in are redirected to the start page. Exception (1.14.6): `<DocumentLink IsPublic="true">` draws a link with a key signed for that document id (Data Protection), which works without signing in. | Endpoint tests (not signed in 401, API key 401, policy not met 403, signed in gets the file, no-store); download in the browser signed in and signed out | B.2 |
| 2.2 ✅ | Blazor Web App hosting model (`App.razor`, `MapRazorComponents`) with **global** `InteractiveServer`, so behaviour is unchanged | Login/logout, authorisation on protected pages, Azure SignalR in production, all languages | B.2 |

Step 2.1 was deployed as release 1.14.0 (2026-11-12), which failed to start on App Service (only a .NET 11 preview runtime there). Release 1.14.1 (2026-11-13) publishes self-contained for win-x86 and runs. See chapter B.1.

Steps 2B.3 (release 1.14.9) and 2B.4 (release 1.14.10, Tellurian.Localization 1.7.0) done 2026-11-14 and checked in production; Markdown pages and the Terms of Use date work as before. The package now publishes with nuget.org Trusted Publishing.

Step 2C.5d code done 2026-11-15, not released yet: instead of writing change log rows by hand, the writes that bypassed the change tracker now go through it, so the interceptor logs them: `ModuleOwnershipService.SaveAssistant` (raw SQL `INSERT`, a workaround from before `BlankTriggerAddingConvention`) adds through EF; the unused copy in `ModuleService` (`AddAssistant`, `SaveAssistant`) is removed; `DocumentService.DeleteAsync` loads the modules, stations and end profiles that refer to the document and clears the references in the same save as the delete (before: five `ExecuteUpdate`s outside that save); `VehicleService`'s four fill-ins for the same keeper load the owner's matching vehicles and change them (before: `ExecuteUpdate`). The read-only stored procedures and `SqlCommand`s (`GetLayoutWaybills2`, `GetGroupWaybills`, `GetStationCustomerWaybills`, `GetEmptyWagonOrders`, `GetAvailableModules`, `GetBorrowableModules`, `RegisteredModules`, `ModuleOwnerNames`) were checked: no writes. **Not logged until stage 5:** `AddGenerated*Waybills` (5.5), the cascade triggers' child deletes (5.7), and the `ModuleOwnership` trigger `AddModuleToGroupLayoutModules`, which adds a group's module to `GroupLayoutModule` (not a cascade trigger; include it in 5.7). *Both `ModuleOwnership` triggers removed 2026-12-09: modules are added to a group's layout only by hand, and `ModuleOwnershipService` removes the old group's layout module in the transfer's save.* Found, not changed: `DocumentService.DeleteAsync` lets any signed-in user delete any document, and deletes a document only when something refers to it. Tests: `BypassedWritesChangeLogTests`. Checked locally against the production database: adding an assistant, deleting a document and the vehicle fill-ins work as before. Deployed as release 1.14.20 (2026-11-15). **Checked in production:** deleting a module's SKP drawing gave `Module` Modified `SkpDrawingId` and `Document` Deleted in one save; adding an assistant gave `ModuleOwnership` Added (person, share 0). A module save 7 seconds after the delete failed on `FK_Module_Document` (logged as Critical): an existing bug, see chapter J.1.

Step 2C.5c deployed as release 1.14.19 (2026-11-15). **Checked in production:** a module saved in the app gave one row (`Module`, Modified, `IsUnavailable`, the signed-in user's id, the time), so the circuit user, the property names and the write on SQL Server work; no warnings or errors in Application Insights after the start. Implemented: `ChangeLog` entity (`Data/ChangeLog.cs`) and `ChangeLogInterceptor` (`Data/ChangeTracking`), registered after `SkipUnchangedValuesInterceptor`. The rows are written right after the save (an added entity's key comes from the database), in a transaction the interceptor starts when the caller has none; a failing log write rolls back the save, and a caller's own transaction (`ModuleService.TransferOwnershipAsync`) is used and left to the caller. The user comes from `CurrentUser` (`App/Security`): the `AuthenticationStateProvider` in a circuit (marked by `CurrentUserCircuitHandler`), `HttpContext.User` in a request. **The context factory is now scoped** (`AddDbContextFactory(..., ServiceLifetime.Scoped)`), so each circuit or request gets its own interceptor. Retention (`ChangeLog` section in `appsettings.json`): `MaxRowsPerObject` 100, deleted in the same transaction; `MaxAgeDays` 730, at most once a day per process (`ChangeLogCleanupSchedule`), after the save, oldest ids first (SQLite can't compare `DateTimeOffset`), failures logged as Error 2001. Only entities with a single `int` key are logged. Tests: `ChangeLogInterceptorTests` (add, change, delete, unchanged, no user, sync save, rollback, caller's transaction, both retentions, a service save) and `CurrentUserTests`.

Step 2C.5b deployed with 2C.5a as release 1.14.18 (2026-11-15); after the start only the 5 known EF Core warnings, no errors or failed requests: `Data/ChangeTracking`: `EntityEntryExtensions` (`ModifiedProperties()`, `IsModified`, `HasChangedValue`) and `SkipUnchangedValuesInterceptor`, registered in `Program.cs` and in the tests' SQLite factory. The last forced state (a new person with an existing user, `PersonService`) now loads the user and uses `SetValues`; `GetState()` is removed. **Rule from now on:** an entity attached and forced to `Modified` is not saved (its original values are the attached ones); load it and change it, or use `SetValues`. Tests: `SkipUnchangedValuesInterceptorTests` (no `UPDATE` for an unchanged save, only the changed columns in a partial update, forced `Modified` not saved, add and delete still saved) and the 2C.5a tests, now with the interceptor. Checked locally against the production database: unchanged saves show "no modification", changed saves "saved".

Step 2C.5a (release 1.14.18): the five saves load the row and use `SetValues`; `SaveWithChangeDetectionTests` against SQLite. All the changed saves (group, group member, module standard, person, module ownership) checked locally against the production database. Published to production ahead of the code: the table `ChangeLog` (unused until 2C.5c) and the column `Country.IsoCode` (nullable; the entity got the property in the same commit).

Step 2C.4 deployed as release 1.14.17 (2026-11-15), with a security release note bullet. **Checked in Application Insights:** sign-out (1004), failed sign-in for an unknown address (1003, no id or address), failed sign-in with a wrong password (1002, user id and reason `WrongPassword`) and successful sign-in (1001), each logged once with the expected level and only ids. Lockout and password reset not triggered in production.

Step 2C.3 deployed as release 1.14.16 (2026-11-15); after the start only the 5 known EF Core model validation warnings, no errors.

Start-up log noise fixed 2026-11-15 (release 1.14.15, between 2C.2 and 2C.3): (a) the `FileNotFoundException` came from the site extension **ASP.NET Core Logging Integration** (`Microsoft.AspNetCore.AzureAppServices.SiteExtension` 7.0.9), which injects `Microsoft.AspNetCore.AzureAppServices.HostingStartup` (through `ASPNETCORE_HOSTINGSTARTUPASSEMBLIES`, `DOTNET_ADDITIONAL_DEPS` and `DOTNET_SHARED_STORE`) for App Service file logging, which is off; a self-contained app can't load it. The extension was removed. Also removed: the leftover settings of the codeless agent, Profiler and Snapshot Debugger (`APPINSIGHTS_*`, `*_EXTENSION_VERSION`, `XDT_*`), and `ASPNETCORE_HOSTINGSTARTUPASSEMBLIES=Microsoft.Azure.SignalR`, which the platform had overridden all along (so the Azure SignalR hosting startup never ran; the app calls `AddAzureSignalR` itself). (b) The SignalR handshake timeout is 30 seconds (`AzureSignalRHubOptions`), the most the Azure SignalR SDK accepts, and `Microsoft.Azure.SignalR` logs from *Error*. **Checked in Application Insights:** no `FileNotFoundException` after the extension was removed (first start without it 03:56 UTC), and no SignalR warnings from the 1.14.15 starts (04:00 UTC). What remains at each start: 5 EF Core model validation warnings (`Microsoft.EntityFrameworkCore.Model.Validation`), for 2C.3 or the agent (2C.6).

Step 2C.2 deployed as release 1.14.14 (2026-11-15), with the release note bullet for the error message in the page. The first entries after the start: the start-up `FileNotFoundException` (hosting startup assembly) is logged by the framework itself (`Microsoft.AspNetCore.Hosting.Diagnostics`) as **Critical**, so it shows up in the Critical query until it is fixed; the `handshakeTimeout` exception comes from `Microsoft.Azure.SignalR.NegotiateHandler` as *Warning*, at each negotiation (each new connection), not only at start; and EF Core model validation writes 5 warnings at start. All three were there before (the agent sent *Warning* and higher too) and are candidates for the first runs of 2C.6 or for 2C.3.

Step 2C.1 deployed as release 1.14.12 (2026-11-15): daily cap 0.15 GB set on the workspace; request and dependency telemetry kept (decided). The codeless agent was turned off just before the deploy: its last entry is 02:47 UTC, the distro's first 02:51, so nothing was sent twice. The distro's first exceptions show the causes of the two exceptions that recur at every start (about 1,400 each per 30 days, the F1 plan restarts often): (a) `FileNotFoundException`, *Startup assembly Microsoft.AspNetCore.AzureAppServices.HostingStartup failed to execute*: the App Service injects that hosting startup, but it isn't in the self-contained publish; (b) `ArgumentOutOfRangeException` for `handshakeTimeout`: the `HandshakeTimeout` of 1 minute in `AddSignalR` is outside what the Azure SignalR SDK accepts. Both are fixed in 2C.3 or as separate small steps.

Step 2B.1 (inventory, 2026-11-14) and 2B.2 (one resource project, release 1.14.8, 2026-11-14) done; 1.14.8 checked in production, the public API output is byte-identical.

Step 2.2 deployed as release 1.14.7 (2026-11-14): checked locally against production (read-only) and in production, including Azure SignalR. **Stage 2 complete.**

Step 2.2B deployed as release 1.14.5 (2026-11-14), public document links in 1.14.6; download checked in production. 1.14.6 also added the localised error and site unavailable pages: the deploy workflow uploads `app_offline.htm`, and the app released its files without stopping the site.

Step 2.2A deployed as release 1.14.4 (2026-11-14); login and logout checked in production. The site answers `503` for about two minutes after a deploy (cold start after the stop and start).

Step 2.1C deployed as release 1.14.3 (2026-11-14), with the encoder fix: cargoes, languages and meetings are byte-identical to the production baseline from before 2.1B, an empty result is `200` with `{"$id":"1","$values":[]}`, and the layout vehicles endpoint gives `404` and is gone from the OpenAPI document.

Step 2.1B deployed as release 1.14.2 (2026-11-14). The first deploy failed: with self-contained publishing the worker process locks the runtime files in `wwwroot` (KuduSync stopped at `aspnetcorev2_inprocess.dll` while Kudu reported success), so the workflow now stops the site during the deploy. Compared with the production baseline, 1.14.2 returns the same data and status codes, but escapes non-ASCII letters as Unicode sequences (`ä` became backslash-u00E4): MVC's output formatter used `JavaScriptEncoder.UnsafeRelaxedJsonEscaping` when no encoder was configured. Fixed in `PublicApiJson` and covered by a test, for the next release. Implemented: `SourceCode/Api` with `MapPublicApi()`, `ApiKeyFilter` (header `X-API-Key` or query `apiKey`, as before) and `PublicApiOk<T>`, a typed result that writes the former MVC JSON format and documents its type in OpenAPI. `Data.Api.LayoutVehicle` replaces the entity. Tests compare each endpoint's JSON with the former controller options. Differences consumers might notice, all for errors only: the `404` body for an empty result is now a plain problem details object (without `$id`, not indented), and an unknown `/api` path with a valid key gives `404` instead of the app's HTML page.

Production baseline taken 2026-11-14 before deploying 2.1B (responses saved outside the repo, to compare after the deploy): cargoes, languages and meetings return `200` in the expected format. **`/api/layouts/{id}/vehicles` returns `500` for every layout:** the `LayoutVehicles` view was removed from `Database.sqlproj` in release 1.11.9 (commit `e3f25aa`), but the entity `Data.LayoutVehicle`, `LayoutService.GetLayoutVehicles` and the endpoint were kept. 2.1B doesn't change that (structure only). **Decided:** remove it in step 2.1C, together with the entity, `DbSet` and service method, until participants can add their vehicles to a layout. A future endpoint then gets a new design.


### Stage 2B: localisation in one place, with Tellurian.Localization
All translations in one resource assembly, and the app's own localisation code replaced by the NuGet package **Tellurian.Localization**. Structural change: the texts users see stay the same. See chapter G.

| # | Step | Verification | Chapter |
|---|---|---|---|
| 2B.1 ✅ | Inventory: all resource files and keys, duplicates and conflicts between them (same key, different texts), and the app's localisation code with its Tellurian.Localization counterpart. Decide the target project and the naming of keys. No production change. | Inventory and decisions documented in chapter G | G |
| 2B.2 ✅ | Create the resource project and move all `.resx` files there, merged into one set per language. Resolve duplicates and conflicts. Point all `IStringLocalizer` users to it. | The translation tests (all texts translated, all used keys exist) run against the new location and pass; all languages checked in the browser | G |
| 2B.3 ✅ | Replace the app's language selection and culture handling (`ILanguageService`/`LanguageService`, `LanguageExtensions`) with Tellurian.Localization, a few call sites per release | Unit tests for language selection and fallback; language switch in the browser | G |
| 2B.4 ✅ | Replace the Markdown content loading (`ContentService`, `CultureInfoExtensions.GetMarkdownAsync`, including the `<!-- LastModified -->` line) with the package's Markdown provider, or extend the package where it lacks something | Content pages in all languages; the Terms of Use guard test still gives 2026-01-09 10:25:31 UTC | G, F.2 |
| 2B.5 ✅ | Replace the per-row multilingual column selection (`Data/Extensions`) with the package's object provider, one aggregate per release | Tests per aggregate; names in all languages in the browser | G |

### Stage 2C: logging and Application Insights
Logs we can read in Azure, with levels that mean something, before the larger changes in stage 3, so each of those releases can be "observed for a while" (definition of done, item 4) by looking at real data. Application Insights comes first, so the new log entries land somewhere they can be read. See chapter I.

| # | Step | Verification | Chapter |
|---|---|---|---|
| 2C.1 ✅ | The Microsoft OpenTelemetry Distro in the app, sending to the **existing** `ModuleRegistry` Application Insights resource (connection string already an app setting). The App Service's codeless agent is turned off just before the deploy. Trace-based log sampling **off**, daily cap on the workspace. Saved KQL queries and a "how to read the logs" section in chapter I. **Stays within the free 5 GB per month.** | Requests, exceptions and log entries visible in the portal and through `az monitor app-insights query`, sent by the distro (`sdkVersion`), not the agent (`ar_...`); nothing sent when the connection string is missing (local, tests); volume per day checked after a week | I.2, I.3 |
| 2C.2 ✅ | Unhandled exceptions logged as **Critical** ("Fatal"), once each: HTTP pipeline (the exception handler), Blazor circuits, background tasks and the process. (No alert rule: replaced by the agent in 2C.6.) | Tests with a fake logger per path, and a failing request through the real app logged once as Critical | I.1 |
| 2C.3 ✅ | Handled exceptions logged as **Error**: go through every `catch` (21 today). The services' `LogCritical` for caught SQL errors become `LogError`; silent catches either log or get a comment why not. | Fake-logger tests for the changed services; a list of the catches and the decision for each in chapter I | I.1 |
| 2C.4 ✅ | Security events: successful sign-in **Information**; failed sign-in, sign-out, lockout and password reset request (also when the reset limit is reached) **Warning**. No passwords, user names or e-mail addresses in the log, only ids. | Fake-logger tests for `LoginHandler`, the logout endpoint and `UserService`; sign-in, failed sign-in, sign-out, lockout and reset in development show the expected entries | I.1 |
| 2C.5a ✅ | Saves that attach an entity and force `State = Modified` (or `GetState()`) load the existing row and use `CurrentValues.SetValues` instead, as the other services do: `GroupService` (group, member), `ModuleStandardService`, `PersonService` (person, user), `ModuleOwnershipService`. Same behaviour; prerequisite for 2C.5b, since an attached entity's original values are the attached ones. | Tests against SQLite: a changed save updates the row, an unchanged save writes nothing (count 0), a new entity is added | I.1 |
| 2C.5b ✅ | Extension methods `entry.ModifiedProperties()` (the properties whose current value differs from the original) and `IsModified` on the result. A `SaveChangesInterceptor` resets properties marked modified with an unchanged value, and an entry with nothing changed to `Unchanged`, so a save without changes doesn't reach the database. **Behaviour change** (no release note: invisible to users). | Unit tests for the extensions; interceptor tests against SQLite: an unchanged save gives no `UPDATE`, a partial change updates only the changed columns | I.1 |
| 2C.5c ✅ | **Change log in the database:** table `ChangeLog` (SQL project + entity), written by the interceptor in the same transaction: entity type, key, operation, changed property names (no values), user id, time. The user comes from a scoped `ICurrentUser` (`AuthenticationStateProvider` in components, `HttpContext` in endpoints), through a scoped context factory, so the services don't change. Retention by age and per object, configurable, cleaned up on save. No GUI. | Tests against SQLite that a create, update and delete each give one row with user, entity, key and property names; retention tests; a save in development gives a row | I.1 |
| 2C.5d ✅ | Explicit change log rows for the writes that bypass the change tracker (`ExecuteUpdate`/`ExecuteDelete`, `SqlCommand`, stored procedures), or a documented decision per write to wait for stage 5. **Decided 2026-11-15:** explicit rows for the `ExecuteUpdate`/`ExecuteDelete` calls (`DocumentService`, `VehicleService`, `ModuleOwnershipService`, `ModuleService`), which stage 5 keeps; the `AddGenerated*Waybills` procedures wait for 5.5 and the cascade triggers' child deletes for 5.7, where they go through `SaveChanges` and are logged without extra code. The other stored procedure and `SqlCommand` calls only read (check each in the step). | Tests per write, or the list with decisions in chapter I.1 | I.1 |
| 2C.7 ✅ | **Documents: permissions, no new orphans, station link** (done before 2C.6, released after 2C.5d). Upload and delete check that the user may edit every object that refers to the document, worked out from the database; a refusal is a Warning security event (1008). Deleting a station deletes its document too (a module delete already did; a document belongs to one object only). The station upload links the right station. (The stale page after a delete was released ahead in 1.14.21.) `RemoveUnreferencedDocuments` also checks `ModuleEndProfile`; the user runs it once after the release. **Security release note.** | Tests per role for upload and delete, for module and station deletes (documents gone, shared ones kept) and the station link; in production: the list of orphans before, the count after the clean-up | J |
| 2C.6 ✅ | **Daily log review by an agent**, instead of alert rules: a scheduled GitHub Actions workflow runs Claude Code, which reads the last 24 hours from Application Insights (read-only), analyses errors and unusual patterns, and opens a pull request with a fix (or an issue when there is no clear fix). The user is notified through the GitHub app. | A dry run on a known problem (the two start-up exceptions) gives one pull request with a fix and nothing private in its text; a day without problems gives no pull request or issue; the agent can't push to `master` | I.5 |

All of 2C is released as 1.14.x. The GUI for the change log ("last changed by … at …", a history list) comes later, as an SSR page in stage 3. Each step is invisible to users (except 2C.2, see its release note), so the release notes get `- Maintenance update.`, except a security-related bullet if wanted for 2C.4.

### Stage 3: SSR, page group by page group
Releases in this stage are **1.15.x**, starting with 1.15.0 for the first step; the release that completed the full SSR implementation was **1.16.0** (see the rules above).

**How pages move (decided 2026-11-16, step 3.1):** each page group that becomes static SSR gets `@attribute [ExcludeFromInteractiveRouting]`; the other pages stay interactive, layout included, so the error boundary (2C.2) and the notifications keep working there unchanged. A static page with an interactive part gets it as an island (`@rendermode` on that component). Moving between a static and an interactive page is a full page load. When the last page is static, `<Routes>` becomes plain static and the attribute is removed. The alternative, a `@rendermode` on each of the 79 pages with an always static layout, was turned down: it would need an error boundary in every page, `NotificationArea` as its own island and a reworked `HeadOutlet` before any page could become static.
| # | Step | Verification | Chapter |
|---|---|---|---|
| 3.1 ✅ | **Opt-out per page** (decided 2026-11-16): `<Routes>` and `<HeadOutlet>` stay interactive, except for a page marked `[ExcludeFromInteractiveRouting]`, which is static SSR with its layout (`HttpContext.AcceptsInteractiveRouting()` in `App.razor`). The layout works in both modes: the menu toggle is a checkbox with a label, the language flags are links (`target="_top"`, a full load). **New layout** (decided 2026-11-16): one sticky top bar at all widths (toggler and app name left, user and general links right) and a drop-down menu on the left, as wide as its texts, closed by a click outside it; the fixed sidebar is gone. Below 900 px, Terms of use, Contact, About and the user's name move into the menu (the flags stay in the bar: the app is made for desktops and tablets, not phones); on wider screens the name is in the top bar, beside the user icon (whose tooltip and `aria-label` give name and role). `AppButton` opens a new tab with a link (no `IJSRuntime`). `NotFound.razor` is the first static page, to try the static layout in production. `EditTemplate` and `AppInput*` move to 3.4, `Paginator` to 3.3, where they are first needed. | All interactive pages behave as before; an unknown address shows the static page with the menu, the login form and (signed in) the language links; the menu opens and closes on a narrow screen in both kinds of page | C.1, C.2 |
| 3.2 ✅ | Read-only and content pages → static SSR: About, Contact, Release notes, `/Content/{name}` (articles and help) and the tools content pages (Tools, UIC numbering, loco preparation guide). `CacheView` only for Release notes (fetched from GitHub; 30 minutes); the local Markdown is cheap to render. `<html lang>` follows the UI culture (it was always `en`). | Pages work with JavaScript turned off, all languages; tests: static rendering in German, Tools still requires sign-in | C.2 |
| 3.2b ✅ | Home and Terms of use → static SSR: Accept as a POST form (antiforgery) instead of `AppButton`; Home's redirect to Terms of use as an SSR redirect. `PageHeading` hides its help toggle and back arrow on static pages (`RendererInfo.IsInteractive`); 3.3 needs static versions of them (help as `<details>`, back as a link). `MapStaticAssets().ShortCircuit()`: stylesheets and scripts skip authentication, whose claims transformation ran three database queries for each of them for a signed-in user (a full page load, about 2 s against the remote database during development) | Accepting the terms works without JavaScript; a user who hasn't accepted is sent to Terms of use | C.2 |
| 3.3a ✅ | Print previews → static SSR (suggested 2026-11-16): waybills, empty wagon orders and tickets, and also name badges, wagon error cards and the wiFRED throttle preview: every page on `PrintLayout`, pure output. The waybill and empty wagon order pages keep "Creating report" with `[StreamRendering]` (print previews are used with JavaScript on) | Print layout and page breaks as before in all report variants; tests: every `/reports/` route and every page on `PrintLayout` is excluded from interactive routing | C.2 |
| 3.3 ✅ | List pages → SSR: filters as GET forms in the query string, QuickGrid URL paging. **Up to three list pages per release** (decided 2026-11-17, after Cargo types, Persons and User administration proved the pattern; it was one). Remove the page's LocalStorage use; the last one removes the package. **Streaming** (decided 2026-11-17): no `[StreamRendering]` by default (a fast query would flash "Loading", and streamed content needs JavaScript); add it only to a page measured as slow (about 0.5 s or more in Application Insights once the page is static, such as the stored-procedure lists). A streamed page must decide not found and redirects before its first `await`, since the status and headers are sent with the placeholder. With the first streamed page, check that an exception after streaming has started is still logged once as Critical (2C.2). | Shareable URLs, back button, filters | A.5, C.2 |
| 3.4 ✅ | Forms pilot `Region`: form model + mapping extensions + DataAnnotations + localisation + SSR form handling | Mapping, round-trip and validation tests; client-side and server-side validation in all languages | C.3, C.4 |
| 3.5 ✅ | Custom validation attributes + JS validators (`OrdinaryText`, `ValidYear`, …). Capitalisation is not validated but corrected when saved (`AsCapitalizedName`, decided 2026-11-18). Rules that need the database become asynchronous attributes or `IAsyncValidatableObject` (server only in static SSR): the same person registered twice, the same email for two users, and similar | C# and JS tested against the same table of test values; the asynchronous rules against SQLite | C.3 |
| 3.6 ✅ | Remaining forms, **one aggregate per release**. The last one removes FluentValidation, Blazored.FluentValidation and `App/Validators`. **Station customer form** (noted 2026-11-18): an administrator can move a freight customer to another station from the form, as for external station customers (`MoveCustomerAsync`), to correct a customer added to the wrong station; today it is only possible by saving with another station id (`StationCustomerService.SaveAsync` allows it when the user may edit both stations, since 1.15.10). | As in 3.4 | C.3, C.4 |
| 3.7 ✅ | Remaining interactive islands + `AutoPause`. Evaluate the Azure SignalR Service; **the goal is to remove it** (about $50 per month, the largest cost) and use the app's own SignalR. | Number of circuits and connections in Azure before/after | C.5 |

**Step 3.4, the forms pilot (2026-11-18):** the region form is a static SSR page (`Regions/Edit.razor`) posting `RegionFormData` (`App/Forms/Regions`). What was learned: (1) **Client-side validation works as documented.** The server renders the rules of the whole form as JSON in a `<blazor-client-validation-data data-rules>` element after the inputs, and `blazor.web.js` finds each input by its `name`; so the `App*` inputs render `name="@NameAttributeValue"` (also what binds the POST) and, on a static page only, their own `ValidationMessage` (`ShowFieldValidationMessage`), where the browser puts its messages; `EditTemplate` with a `FormName` is the static form (`DataAnnotationsValidator`, no `ValidationSummary`, `Enhance`), without it the interactive one with FluentValidation, so the other forms are unchanged until they move. Built in and in the browser: `Required`, `StringLength`, `Range`, `RegularExpression`. Our own attributes (`[OrdinaryText]` in `App/Forms/Validation`, the rules in `TextRules`) run on the server only until step 3.5 adds their JavaScript. **Capitalisation is corrected, not validated** (decided 2026-11-18): the service capitalises names when saving (`AsCapitalizedName` in Data, one set of rules per `NameStyle`: places and groups, first names, middle and last names with their particles, first letter only), and the form shows the corrected name after saving. A name in capitals only is first made lower case; otherwise only first letters change, so "McDonald" stays. Persons are corrected the same way (`PersonService`; their validator no longer checks capitals). The remaining FluentValidation validators use the same rules (`IsCapitalizedName`: valid when the correction would change nothing), so validation and correction can't differ. (2) **Localisation:** `AddValidation(options => options.LocalizerProvider = ... Strings)` in Program.cs; `[Display(Name = "Key")]` is the display name; a message is a template whose `{0}` is the display name, found by the key `<AttributeName>_Error` (`RequiredAttribute_Error`, `StringLengthAttribute_Error`, `OrdinaryTextAttribute_Error`, ...), or by `ErrorMessage = "Key"` when one attribute needs another text (`MustBeSelected_Error` for a list, `MustBeColor_Error` for the colour pattern). The texts sent to the browser are the same localised ones. A missing key silently gives the English default, so a test checks every display name and message key of the form models, and another runs the app's validation in Swedish, German and English. The old FluentValidation messages are fragments ("must be selected") and can't be reused as templates. (3) **Form model:** a list with "Select ..." as option 0 is an `int` with `[Range(1, int.MaxValue)]` (the `AppInputSelect` component), not `int?`; the id comes from the address, never from a hidden field; `AsEntity(existing)` changes only the form's fields, and the text colour follows the background as before. Invalid posted values are shown again with the server's messages. **After saving, the form is shown again** (decided 2026-11-18): a redirect to the form's own address (a new region to its new id), which reads the region back, so the user checks what was saved, including corrections, and decides when to go back to the list (back arrow); the result is a one-time message. A failed save shows the posted values again with an inline message. This is the pattern for every form. **Region colours** (decided 2026-11-18): only Yellow, Red, Green, Blue, Brown, Black, Orange, Purple, Pink and White, in that order (`RegionColors` in Data), chosen in `AppInputColorSelect` (each option in its colour, the name in the contrasting text colour), checked with a built-in `[RegularExpression]` (also in the browser) and again by `RegionService`; a region whose stored colour is none of them (24 of the 49 in production, 2026-11-18) gets its colour chosen again when edited. (4) **Found on the way:** `RegionService.SaveAsync` let only global administrators save (`IsGlobalOrCountryAdministrator()` without a country), although country administrators see Edit; now a country administrator may save the regions of their own country (the region's old and new country are both checked). **Rule for every form (decided 2026-11-18):** only a global administrator selects a country; for a country administrator the country is always their own (the list is shown disabled, and the page sets the value before the posted form is validated, since a disabled field isn't posted). The one exception: a country administrator may add participants from any country to a meeting. The FluentValidation "ordinary text" rule showed its resource key (`MayOnlyContainOrdinaryText`, which doesn't exist) instead of a text. Checked against the read-only production database: input names, the emitted rules and messages, the server's messages after an invalid POST, and that a valid POST reaches the save. **Still to check in a browser** before release: the messages appear while typing and block the submit, in all five languages, and a real save.

**Plan for step 3.5 (decided 2026-11-19):** **correct when saving rather than validate** wherever the intention is clear; validate only what can't be corrected. The corrections live in Data (as `AsCapitalizedName`), are applied by each service in `SaveAsync` and tested on their own; the form is shown again after saving, so the user sees the result. The browser validators must accept what the server corrects. Per rule:
- **Capitalisation** (`MustBeCapitalizedCorrectly`): dropped; corrected for Group, Module, Operator, Station, StationCustomer, ExternalStation and ExternalStationCustomer when their forms move.
- **Ordinary text** (`[OrdinaryText]`): typographic quotes and dashes, non-breaking space, decomposed accents (Unicode normalisation), zero-width and control characters, surrounding and repeated spaces are corrected; only characters without a Latin equivalent are refused.
- **Email addresses**: trimmed, `,`, space or line break as separator becomes `;`, empty entries and duplicates removed, lower case; an invalid address is refused. **Loco addresses**: spaces removed, `;` or space becomes `,`, reversed ranges turned, duplicates removed, sorted; an invalid part is refused. **MAC address**: any common notation saved as `AA:BB:CC:DD:EE:FF`; not 12 hex digits is refused. **Hex colour** (if kept): `#` added, short form expanded, upper case.
- **0 means empty** for optional numbers (`IsEmptyOrInclusiveBetween`, `MustBeDccAddressOrEmpty`); the range is a built-in `[Range]`. `MustBeSelected` becomes `[Range(1, int.MaxValue)]`, `MustBeEnumValue` is dropped (a select list offers only valid values), `MustBeValidHour` and `Data/Extensions/ValidatorsExtensions.cs` (unused) are deleted.
- **All text fields** are trimmed, and an empty optional field is saved as `null`.
- **Rules that need the database** (the same person twice, the same email for two users) are new, server only.

**Step 3.5, part 1 (1.15.14, 2026-11-19):** the corrections are in `Data/Extensions/InputCorrectionExtensions.cs` (`AsOrdinaryText`, `AsNullIfEmpty`, `AsEmailAddresses`, `AsLocoAddresses`, `AsMacAddress`, `AsHexColor`, `AsNullIfZero`) and the period in `Data/YearPeriod.cs`, all tested in Data.Tests (the overlap also against the SQL's expression). `[OrdinaryText]` accepts what `AsOrdinaryText` corrects and emits the client rule `ordinarytext` (`IClientValidationRuleProvider`); its validator is in `wwwroot/js/form-validation.js`, loaded after `blazor.web.js` in `App.razor`, which registers it with `Blazor.formValidation.addValidator`. App.Tests runs the C# rule and the script (in Jint) against the same table of values; found on the way: Jint iterates a string by text element, so `"
"` is one, and the script iterates by code point explicitly. `RegionService` corrects name and description. Checked against the read-only production database: the region form emits the `ordinarytext` rule with its localised message and loads the script. **Still to check in a browser:** the message appears for, say, Cyrillic text in the description, and typographic quotes pass and are saved plain. **Languages (2026-11-19):** the app is used in Norway, Sweden, Finland, Denmark, Germany, Poland, the Czech Republic, Slovakia, Austria, Hungary, Italy, Switzerland, France, the Netherlands, Great Britain, Luxembourg and Belgium. All their letters are ordinary text (ẞ, º and ª added). The capitalisation needs the **kind of name** (`NameStyle`: `FirstLetter` for stations, signatures, modules and freight customers; `AllWords` for places and regions; `GivenName`; `FamilyName` for middle and last names; and the new `Organisation` for groups, companies and operators, which writes legal forms such as "GmbH", "e.V.", "Sp. z o.o." and "S.p.A." as they should be and keeps short words in a name in capitals only, "MEC", "FREMO"), but **not the language**: one shared list, where words that conflict between languages are left out ("by": English "Stoke-by-Nayland", Danish "Den Gamle By"); the language can be added later as an optional parameter. Also handled: French and Italian elisions ("Cortina d'Ampezzo", "Pont-l'Évêque", "L'Aquila"; in family names the elision is kept as typed, "d'Artagnan", "D'Alessandro"), Dutch "IJ", "Mc" and "O'". Not correctable: an ß in a name typed in capitals ("GROSSENHAIN" becomes "Grossenhain"), and Hungarian õ/û typed for ő/ű. Found on the way: since 1.15.12 the validators refused station signatures in capitals ("FF") and group short names such as "MEC", since they were checked as place names; signatures and the group short name (an abbreviation: "MEC", "KdMJK", "FREMOsued") now use `FirstLetter`. Checked against the names in production (2026-11-19): of 507 place names 2 change ("SÖdeR", "Nord-est"), of 414 given names 1 (jumbled capitals), no family names, signatures, station names or short names. On the way: each run of letters gets its capital ("Horten/Jæren", a name in quotation marks; "S:t" is one run), Dutch "'s" and "'t" stay lower case, and in organisation names a word with two or more capitals is kept as an abbreviation. Each form gets its kind of name per field when it moves (3.6); Data.Tests has a table of place names from all the countries.

**Step 3.5, part 2 (1.15.15, 2026-11-19):** unused validation code deleted (Data's old `ValidatorsExtensions`, `RegionValidator`, `MustBeValidHour`; Data no longer references FluentValidation). Each entity is corrected when saved by `CorrectInput` (`Data/Extensions/EntityCorrectionExtensions.cs`, called first in each service's save): the kind of name per field, year periods, zero as empty, email and loco addresses, MAC address, colours. The interactive validators no longer check capitals; addresses, years (`MustBeYearOrEmpty`: 1900 to 2100, vehicles from 1850, 0 accepted, reversed years accepted since they are swapped), MAC and DCC addresses and colours are checked as they will be after the correction. Ordinary text stays strict in the interactive forms until each form moves (3.6), when its service also corrects it. `MustBeSelected`, `IsRegionRequired` and `MustBeEnumValue` stay until their forms move. No operator form exists yet, so `OperatorValidator` is unused. **Rules that need the database** (`Services/Extensions/PersonDuplicateExtensions.cs`, checked by `PersonService` when saving): another person in the same country with the same first name, last name and city (ignoring case; none in production 2026-11-19, while four names exist twice in other cities), and an email address that is another user's sign-in address (decided 2026-11-19: all of a person's addresses, not only the first; one case in production, person 345 with the address of user person 325, Norway). A sign-in address belongs to one user and their own person only: `UserService.SetEmailAsync` refuses an address that is another user's or among another person's addresses, and `FindOrCreateAsync` creates a user only for exactly one person with the whole address (it matched part of an address, and threw when two persons shared one).

**Step 3.6, the first form: cargo (1.15.18, 2026-11-19).** `Cargo/Edit.razor` is a static SSR form posting `CargoFormData` (`App/Forms/Cargos`), as the region form; `CargoValidator` is deleted. Learned: (1) **The browser only gets the validation rules of inputs placed directly in the form**, not of inputs inside another component of ours (`AppYearPeriod` wrapping two `AppInputNumber` got no rules, the same inputs directly in the form did). So the years are two `AppInputNumber` in the form, with `AppYearPeriodHint` beside them, and no wrapper components around inputs. (2) **`[Range]` on a nullable number gets no browser rule**, and it refuses 0, which the correction saves as empty; the years have our own `[YearOrEmpty]` (`App/Forms/Validation/TextAttributes.cs`, client rule `yearorempty`, tested against the same table as C#), and are `int?` in the form model (`short?` in the entity, cast in the mapping). The message keys: `YearOrEmptyAttribute_Error`, and `RangeAttribute_Error` for other ranges. (3) `AppInputNumber` and `AppInputCheck` now work in static forms (`name`, field message; the check box posts `value="true"`); `AppInputNumber` no longer turns an emptied nullable field into 0, and parses decimals invariantly first, as a number field sends them. (4) **`IsGlobalOrCountryAdministrator()` without a country is true only for global administrators** (a country administrator needs the country's id); cargo types are now explicitly for global administrators (`IsGlobalAdministrator()` in `CargoService` save, delete and find, the list and the form). Before, `SaveAsync` and `DeleteAsync` only required a signed-in user. Checked locally against the read-only database: names, check boxes and hint; the rules, also `yearorempty`; an invalid POST shows the server's localised messages with the posted values. **Still to check in a browser:** a real save, and the messages while typing.

**Step 3.6, WiFRED throttles (1.15.19, 2026-11-20).** `WiFredThrottles/Edit.razor` is a static SSR form posting `WiFredThrottleFormData` (`App/Forms/WiFredThrottles`); `WiThrottleValidator` and the interactive rules `MustBeMacAddress` and `MustBeDccAddressOrEmpty` are deleted. The country choice for throttle managers is a `ListboxForm` (GET, `?country=`) above the form; a validated throttle's locked MAC address is set from the stored throttle before validation, since a disabled field isn't posted. Our own attributes now: `[OrdinaryText]`, `[MacAddress]` (any notation `AsMacAddress` understands) and the abstract `WholeNumberOrEmptyAttribute` (client rule `numberorempty`: empty, zero or less, or a whole number in its range) with `[YearOrEmpty]` and `[DccAddressOrEmpty]`, each with its own message key; all tested against the same tables in C# and JavaScript. **Security:** `WiFredThrottleService.SaveAsync` only required a signed-in user and found the stored throttle by id *or* MAC address, so anyone could change anyone's throttle, a new throttle with an active throttle's MAC address overwrote it, and an edit with another throttle's MAC address made the lookup throw. Now a throttle manager may save any throttle and others only their own, to themselves; an edit is found by id, a new throttle by MAC address (a deleted one may be registered again, an active one gives the "duplicated" message). The first asynchronous rule: `[UniqueMacAddress]`, an `AsyncValidationAttribute` asking `IWiFredMacAddresses` (implemented by `WiFredThrottleService`), checked on the server only since client validators are synchronous; the form model carries `ThrottleId`, set by the page from its address and never posted, so an edited throttle may keep its own address. The database's unique index stays the final guard. Checked locally against the read-only database: names, all rules (`macaddress`, `numberorempty`), and an invalid POST with the server's localised messages. **Still to check in a browser:** a real save, as owner and as throttle manager (the country choice), and a validated throttle.

**Step 3.6, external stations (1.15.20, 2026-11-20).** `ExternalStations/Edit.razor` is a static SSR form posting `ExternalStationFormData` (`App/Forms/ExternalStations`); `ExternalStationValidator` is deleted. Any user may add and edit external stations (as before); a saved station's region can't be changed (the service refuses it), so the list is disabled for a saved station and the stored region set before validation, as the throttle's MAC address, and the list shows the regions of the station's own country. `ExternalStationService.SaveAsync` treated an unchanged save by the super user as a save, so it reported "Saving failed"; now an unchanged save is "No modification" for everyone. An empty international name is saved as null. Checked locally against the read-only database: fields, rules, an invalid POST with the server's messages, and an unchanged POST of a saved station ("No modification"). **Still to check in a browser:** a real save, new and edited. Next in this aggregate: the external station customers form (`StationCustomerEdit.razor`, with its cargo list).

**Step 3.6, external station customers (1.15.21, 2026-11-20).** The customer and its cargo flows are separate static forms (decided 2026-11-20): `ExternalStations/StationCustomerEdit.razor` posts `ExternalStationCustomerFormData` (name and years) and lists the cargo flows, each edited on `StationCustomerCargoEdit.razor` (`ExternalStationCustomerCargoFormData`); Delete is a `?delete={id}` link with a POST confirmation, as on the groups list, and the super user's "move to another station" is a small POST form. The ids come from the address, and the customer must be at the station, and the flow belong to the customer, in the address; `ExternalStationService.SaveCargoAsync` and `DeleteCargoAsync` check the flow's customer, so another customer's flow can't be changed or deleted. `ExternalCargoesEdit` and the two validators are deleted. Other cargo names are corrected as the cargo types' (`Sentence`). Checked locally against the read-only database: both forms with all rules, the flows table, the delete confirmation, invalid POSTs with the server's messages, and a customer opened under another station (no form). **Still to check in a browser:** saving a customer, adding, editing and deleting a cargo flow, and moving a customer. The module stations' customers (`Stations/CustomerEdit.razor` with `CustomerCargoesEdit`) can follow the same pattern.

**Step 3.6, module station freight customers (1.15.22, 2026-11-20).** The same pattern as the external station customers: `Stations/CustomerEdit.razor` posts `StationCustomerFormData` (`App/Forms/StationCustomers`: name, comment, track or area, colour, years) and lists the cargo flows, each edited on `Stations/CustomerCargoEdit.razor` (`StationCustomerCargoFormData`); Clone is a link to a new flow with another flow's values (`?clone={id}`), Delete of a flow and of the customer a link with a POST confirmation. Only those who may edit the station get the forms (before, anyone signed in saw them, and only saving was refused). `StationCustomerService.SaveAsync` saves only the customer's own fields (it replaced the whole set of cargo flows, silently dropping incomplete ones); `SaveCargoAsync` and `DeleteCargoAsync` touch only the customer's own flows; **the move** asked for in 3.6 is `MoveCustomerAsync`, a POST form for global administrators and the country's administrators, to any station of the country (both stations must be editable). Changed on the way: the packaging units are no longer filtered by the quantity unit (that needed a circuit), as on the external customers' form; the ready time has one label, `ReadyTime` ("Loading/unloading ready"), instead of one following the direction; 0 as max trainset length is saved as empty; the comment, the track or area texts, the wagon class and the special name are corrected as ordinary text. **Colours (decided 2026-11-20):** the customer's and the cargo flow's colours are the ten region colours, chosen in `AppInputColorSelect`, now round swatches without names (the name is the tooltip and is read by screen readers; the region form shows them too). In production 250 of about 790 customers and 140 cargo flows had other colours (2026-11-20); a form shows such a colour as `RegionColors.Nearest` (by hue, saturation and lightness: greys and very light or dark colours become white or black, light reds pink, dark reds and oranges brown; distance in RGB made light greens and greys pink), and `CorrectInput` saves it so; records that aren't edited keep their colour. `CustomerCargoesEdit`, the two validators and the FluentValidation colour rule and `AppInputColor` are deleted. Checked locally against the read-only database: both forms with their rules, the flows table, the move list, the delete confirmation, invalid POSTs with the server's localised messages, an unchanged save, and a customer opened under another station (no form). **Still to check in a browser:** saving, adding, cloning and deleting flows, deleting and moving a customer.

**Step 3.6, a freight customer's waybills (1.15.23, 2026-11-20).** `Stations/CustomerWaybills.razor` is static: the list, Update (the `AddGenerated*Waybills` procedures) as a POST form, and Edit links to `Stations/CustomerWaybillEdit.razor`, which posts `StationCustomerWaybillFormData` (days, number of prints, print per operating day, empty and same cargo return; the rest of the waybill stays). Update and Edit only for those who may edit the station (before, everyone saw them; saving was refused). `StationCustomerWaybillsService.SaveAsync` takes the customer id of the address and saves only that customer's waybills. The inline row editor (`CustomerWaybillEdit` component) and the dead page `/Stations/Waybills/{id}/Edit` (not linked, and broken: it passed a parameter the component doesn't have) are deleted. **A slow POST shows that it is busy** (decided 2026-11-20): `wwwroot/js/busy-form.js` shows the element named by the form's `data-busy` (here "Updating waybills", rendered `hidden`), marks the form `form-busy` (buttons dimmed, their icons spinning in CSS, not with reduced motion) and ignores a second submit; the page that comes back has the message hidden again, so nothing is reset. Chosen over `[StreamRendering]`, which would also stream the GET, and whose redirect after streaming has started needs JavaScript anyway; without JavaScript the form posts as usual, only without the message. Tested in Jint (`BusyFormScriptTests`). **Since 2026-12-04 every POST form is marked busy** (users clicked Save again during the few seconds before *Saved*): the icon of the clicked button becomes a spinner and the other buttons are dimmed, `data-busy` only adds the message; the form is marked in the bubble phase, so one that Blazor's browser validation stops is never marked, forms posted to another window are left alone, and a page shown again from the browser's cache (back button) is unmarked. Checked locally against the read-only database: the list, Update for an editor, the form, an invalid POST with the server's messages, and a waybill opened under another customer (no form). **Still to check in a browser:** Update and a real save.

**Leaving a form with unsaved changes (1.15.24, decided 2026-11-20):** `wwwroot/js/leave-guard.js` guards every static form of `EditTemplate` (`data-leave-guard` with the localised question `IgnoreUnsavedChanges` and Yes/No). A form is unsaved when a field differs from the value it was rendered with (`defaultValue`, `defaultChecked`, `defaultSelected`), or when the server marks it (`data-leave-unsaved`: the page answers a POST, which happens only when the save failed or was invalid, since a successful save redirects). A link click is stopped in the capture phase, before Blazor's enhanced navigation, and a `<dialog>` asks; Yes follows the link. Closing the tab, reloading or typing an address gets the browser's own warning (`beforeunload`, whose text can't be set). Not covered: back and forward within enhanced navigation (Blazor handles `popstate`, which can't be cancelled), and the remaining interactive forms. Found on the way: `EditForm` captures unmatched attributes, so its `class` and the guard's attributes go in one `@attributes` splat (setting `AdditionalAttributes` beside `Class` threw on every static form). Tested in Jint (`LeaveGuardScriptTests`).

**Step 3.7, part 2 (2026-11-21, not released): interactive leftovers removed.** The toast notifications (`Notifications/`, `NotificationArea`; no page called them any more), `PageHistory` (a static page's back arrow is its `BackHref`), `PageHeading`'s and the inputs' interactive branches, `EditTemplate`'s `OnDeleteCallback`, `TableTemplate`'s inline edit mode, the unused `AppModalDialog` and `PropertyList`, `MailCopyButton`'s JS interop and the nav menu's click handler are removed. The error boundary in `MainLayout` stays (it logs and shows a message when a page fails while rendering). `AutoPause` (pausing idle circuits) no longer applies: there are no circuits. **Step 3.7 is done in code; the Azure SignalR Service resource and its App Service setting are removed in Azure after the release is deployed.**

**Step 3.7, part 1 (2026-11-21, not released): a static router, no circuits, no SignalR.** `<Routes>` and `<HeadOutlet>` have no render mode, `AddInteractiveServerComponents`, `AddInteractiveServerRenderMode`, the circuit handler and `AddSignalR`/`AddAzureSignalR` are removed, and so are the `Microsoft.Azure.SignalR` package, `AzureSignalRHubOptions`, the `Azure:SignalR` settings and log level, and `[ExcludeFromInteractiveRouting]` on the 82 pages. `CurrentUser` always takes the request's user. Tests: no component sets a render mode, a page has no interactive root, and `/_blazor` is gone. **After deploying (outside the repository):** delete the Azure SignalR Service resource (about $50 per month) and the App Service setting `Azure:SignalR:ConnectionString` (it is unused now); Web sockets and ARR affinity can be turned off on the App Service. Part 2: remove what only interactive pages used (the toast notifications, `PageHistory`, the `RendererInfo.IsInteractive` branches, `OnDeleteCallback`, the error boundary).

**Step 3.6 done (2026-11-21, not released): FluentValidation removed.** With the last interactive form gone, `FluentValidation`, `Blazored.FluentValidation`, `App/Validators` (`OperatorValidator` was unused, `ValidatorsExtensions`) and `EditTemplate`'s FluentValidation branch are deleted; every page is static SSR. Next: step 3.7 (static router, interactive islands, the Azure SignalR Service).

**Step 3.6, invitations and confirmation (2026-11-21, not released); every page is now static.** `Persons/Invite.razor` posts `InvitationFormData` and `Users/Confirm.razor` posts `NewPasswordFormData` (`App/Forms/Persons`). **The user account is created when the invitation is answered** (decided 2026-11-21): a person without a user gets a link with a signed token (`App/Security/InvitationTokens`: person, address, read-only and expiry, Data Protection purpose `ModulesRegistry.Invitation.v1`, 30 days), and `UserService.CreateFromInvitationAsync` creates the user with the password, only for the one person with the whole address and no user yet. Sending an invitation writes nothing; before, opening the invite page created the user. Links of existing users (password reset, invitations sent before) still work, but `Users/Confirm` never creates a user (`FindForConfirmationAsync`; `FindOrCreateAsync` is deleted). **Security:** any signed-in user could invite anyone; now `MayInvitePersonAsync` (a country administrator in the person's country, or one who administers a group the person is a member of), and only a person who may be invited (an email address, never signed in). The personal message is HTML-encoded in the mail. A password field on a static page is never rendered back. The hosting test checks that every page is static (step 3.7 makes the router static).

**Step 3.6, meeting registration (2026-11-21, not released).** `Meetings/Register.razor` is static: those who manage the participants choose a person with a GET form (country and person search, `?country=` and `?person=`, which opens `/Meetings/{id}/Edit/{person}`), Edit is a link and Unregister / Register again are POST buttons; the days and times are posted as `MeetingParticipantFormData` (at least one day, server only; the days between the first and last checked day are filled in when saved, so the interactive All days button and the filling as you check are gone); leaving a layout is a POST button. `Meetings/RegisterModules.razor` is static: joining the layout is a POST button (before, opening the page joined it; a GET must not change anything), the registration's fields are posted as `LayoutParticipantFormData`, and adding a package and removing a module are POST buttons. A service's failure text is shown on the page, since a one-time message takes only a resource key. `MeetingParticipantValidator` is deleted. `LayoutParticipantService.GetByIdAsync` disposes its context. The hosting test's interactive example is now `Users/Confirm`.

**Step 3.6, layouts (2026-11-21, not released).** `Layouts/EditLayout.razor` posts `LayoutFormData` and `EditLayoutStation.razor` posts `LayoutStationFormData` (`App/Forms/Layouts`); the layout's modules page is static with its organisers' filters as a GET form (`?modules=true`, `?places=true`), and a participant's internal waybills page is static. `MailCopyButton` works on static pages (a plain button with `data-copy-text`, handled in `App.razor`). The maximum number of participants is always shown and no layout station field is disabled, since hidden and disabled fields aren't posted; the dependent station settings are made consistent when saved (`WithDataRulesApplied`). `AppInputDateNullable` got a `name`. `LayoutValidator` is deleted. `LayoutService.MayEditLayoutStationAsync` lets the station page show the form only to those who may save it, and an unknown layout station no longer throws. The rights to save were already in `LayoutService` (1.15.x).

**Leaving a form (2026-11-21):** the question is now "stay on the page?" (`StayOnPageWithUnsavedChanges`): Yes stays and is the default, No leaves; `IgnoreUnsavedChanges` is removed. A just opened form no longer counts as unsaved: times are rendered as `HH:mm` and dates with times without seconds, as the browser reports them, and the empty option of a list is marked selected (the guard also takes a list's first option as its default when none is marked).

**Step 3.6, meetings (2026-11-21, not released).** `Meetings/Edit.razor` posts `MeetingFormData` (`App/Forms/Meetings`); `Meetings/Delete.razor` is a POST form, and the meeting's layouts list (`MeetingLayoutsEdit.razor`) deletes a layout with `?delete={id}` and a POST confirmation. `AppInputDate`, `AppInputTimeOnly` and `AppInputMarkdown` got a `name` and the field's message, so they work in static forms; the markdown preview shows the stored text. Locked dates are disabled and the stored dates are used. `MeetingValidator` is deleted. An end date before the start date is corrected; only a changed start date may not be more than a week ago (`StartDateTooEarly_Error`), so a past meeting can still be saved; a module meeting needs the arrival and departure times (server only). `MeetingService.SaveAsync` no longer adds or removes layouts from the posted meeting (layouts are saved by `LayoutService`), and keeps the access key. The rights were already in `MeetingPermissionExtensions` (1.15.x).

**Step 3.6, modules part 2 (2026-11-21, not released).** `Modules/Delete.razor` is a POST form, and `Modules/Transfer.razor` is static: Transfer is `?transfer={ownership id}`, the new owner's country a GET form (`ListboxForm` got `HiddenFields`, since a GET form replaces its action's query string), and the share and new owner are posted as `ModuleTransferFormData`; Remove (an assistant) is `?remove={id}` with a POST confirmation. `ModuleOwnershipService` still decides every transfer. **Security:** any country administrator could delete any module, and a group's module could only be deleted by an administrator; now `MayDeleteModuleAsync`: the sole owner (a person 1/1, or a data administrator of the group owning it 1/1), a global administrator, or a country administrator in an owner's country; assistants don't delete. Assistants' ownership rows are now deleted with the module. A meeting has not ended until its last day is over also for a module (as for stations).

**Step 3.6, modules part 1 (2026-11-21, not released).** `Modules/Edit.razor` posts `ModuleFormData` (`App/Forms/Modules`) and lists the exits; each exit is edited on `Modules/ExitEdit.razor` (`ModuleExitFormData`; `?back=` returns to the module form with its owner), and Delete is `?deleteExit={id}` with a POST confirmation. The documents use `DocumentUploadForm`; the interactive `DocumentUpload`, `ModuleExitsEdit`, `ModuleValidator` and `ModuleExitValidator` are deleted. The length is shown read-only and calculated when saved; 2R and 3R are always shown, since a hidden checkbox isn't posted (all 39 modules in other scales than H0 have 2R). A variant and a box label can't both be given (server only, `VariantOrBoxLabel_Error`; none in production has both). Optional numbers 0 are saved as empty and unknown list values become the default. **Security:** a module was saved with the rights of the owner in the address whatever module id was posted, and any station could be chosen; now `MayEditModuleAsync` (assistants included) for an existing module and its exits, `MayAddModuleForAsync` (`Services/Extensions/ModulePermissionExtensions.cs`) for a new one, and a changed station must be one the user may edit (`MayEditStationAsync`). Part 2: Delete and Transfer.

**Step 3.6, stations (2026-11-21, not released).** `Stations/Edit.razor` posts `StationFormData` (`App/Forms/Stations`; a region is required unless it is a shadow station, checked on the server by `IValidatableObject`), and lists the tracks; each track is edited on `Stations/TrackEdit.razor` (`StationTrackFormData`), a new one starting as a copy of the last, and Delete is `?deleteTrack={id}` with a POST confirmation. `Stations/Delete.razor` is a POST form. The instructions PDF is uploaded with `DocumentUploadForm`, a static multipart form per document (its form name has the object and file extension) whose file is read from the posted form and given to `DocumentService` as an `IBrowserFile` (`FormFileAsBrowserFile`); the modules page will use it too. `StationTracksEdit`, `StationValidator` and `StationTrackValidator` are deleted. Track numbers and usage are corrected as text, and an unknown direction becomes bidirectional. **Security:** a station was saved with the rights of the owner named in the address, whatever station id was posted; tracks could be changed and deleted by any signed-in user; a station could be deleted by any user who could see it; and a country administrator could change documents in any country. Now one rule: `MayEditStationAsync` for a station, its tracks, its deletion and its document, and the new `MayEditModuleAsync` for a new station and a module's documents. An assistant (an ownership with no share) may do what an owner may in these rules: assistants help the owners edit everything about the module, also freight customers and waybills (decided 2026-11-21). A meeting has not ended until its last day is over (as in `PersonDeletionPlan`) also when deleting a station.

**Step 3.6, vehicles (2026-11-21, not released).** `Vehicles/Edit.razor` posts `VehicleFormData` (`App/Forms/Vehicles`); `VehicleValidator` is deleted. The coupling and wheels lists depend on the scale: the page shows those of the stored or posted scale, and `VehicleService.SaveAsync` removes a feature that is not for the saved scale (or not of its kind), so after a change of scale the form comes back with the new lists. The texts are corrected when saved (keeper signature and theme in upper case, the rest ordinary text, empty optional texts as `null`); `Vehicle.FormatData` is gone. The function keys F0 to F29 have no display name, so a message names the key. Length, weight and engine power have server-only ranges. **Security:** `SaveAsync` only required a signed-in user, and a country administrator could load any vehicle by putting their own country in the address; now the owner saves their own vehicles, a country administrator those of owners in the administrator's country, a new vehicle is always the user's own and the owner is never changed by a save.

**Step 3.6, persons (1.15.28, 2026-11-21).** `Persons/Edit.razor` posts `PersonFormData` (`App/Forms/Persons`, with the user's rights when the person is a user), and `Users/Settings.razor` is static: signed in, the user's own settings post `UserSettingsFormData` (email addresses, city, the FREMO prefix until it is set; names and country are shown, changed by an administrator); not signed in, the password reset, where "I have read" is a link to `?read=true` and Send a POST form. `PersonValidator`, `UserValidator`, `UserEditView` and `PasswordResetView` are deleted. New attributes: `[EmailAddresses]` and `[LocoAddresses]` (client rules `emailaddresses`, `locoaddresses`, both accepting what the correction on save understands) and `[FremoMemberNumberOrEmpty]` (1 to 9999999, 0 saved as empty), tested against the same tables in C# and JavaScript. **The email address check is in Tellurian.Utilities (decided 2026-11-21: a cross-cutting concern):** `IsEmailAddress` (one address, the HTML standard's rule) and `IsEmailAddresses` (a list as `AsEmailAddresses` writes it), published as 2.3.0 (2026-11-21); the app's own email regexes in Services and Validators are deleted. **Other generic helpers moved there the same day:** `Truncated(max, ellipsis)` (was `MaxLenght` in Data and an unused `Max` in Services), `WordWrapped(width, lineBreak)` (was `LineWrapped`, which also left a break after the last line), `ToGuidOrNull`/`ToGuidOrNew()` (were `AsGuid`/`AsGuidOrNew`), `ToPeriodText()` for date and year periods (was `AsPeriod`), `ToDateText()`/`ToDateAndTimeText()` (were the app's `DateOnly()`/`DateAndTime()`), and `WithInitialCapital`/`WithInitialLowerCase` for display (were `ToFirstUpperInvariant`/`ToFirstLowerInvariant`); the unused `IsNullOrEmpty` for sequences and collections (Utilities has `IsEmpty`) and `AsValueOrDBNull` are deleted. The files changed in this step use Utilities instead of raw code (`IsEmpty`, `OrEmpty`, `FirstItem`, `ToGuidOrNull`, `EqualsCaseInsensitive`). Left in the app: `ContainsCaseInsensitive`/`StartsWithCaseInsensitive` (filter rules: no value or nothing to find matches), `ToLowerLanguageSensitive`, `AsCultureInfo` and `DccAddressOrNull` (they depend on the app's languages or domain), password hashing, QR codes and the EF query helpers (they would give Utilities dependencies), and `Services/Extensions/IDataRecordExtensions` (about 120 calls; Utilities' version has other parameters and returns `TimeOnly`/`DateOnly`, so it is replaced when a reader is changed anyway). All 623 addresses in production (2026-11-21) pass both the old Services rule and the new one, so no sign-in changes. Corrected on save also: the FREMO prefix and the area of responsibility as ordinary text, a FREMO member number of 0 as empty. **Security (found in the service):** `PersonService.SaveAsync` allowed a country administrator to save persons in any country (`MaySave`'s country check used the administrator's own country), and anyone the page passed as "group administrator" (computed from the group in the address, without checking that the person was in it) to save any person; and every posted right was saved. Now `MayEditPersonAsync` (`Services/Extensions/PersonPermissionExtensions.cs`): a global administrator, a country administrator in the person's country, the person themselves, or one who administers the group's members (`MayAdministerGroupMembersAsync`) for a new person or a member of that group; never read-only. The country: global administrators any, country administrators their own, group member administrators any (members may come from other countries), others keep it. The rights: only a global administrator makes country administrators, the global right can only be removed by its holder (as before), the other rights and the area of responsibility by global and country administrators in the person's country; the service sets back what the user may not change, and copies only the rights and the sign-in address to the stored user (it copied every field of the posted user, so stale sign-in times or attempts could overwrite newer ones). Saving a person never creates or attaches a user (users come by invitation). After saving, the form is shown again, also for a new person added to a group (`Persons/{id}/EditGroup/{groupId}`), who is then added as a member. Unlock is a POST form for administrators. The duplicated area-of-responsibility field is gone, and `ApiKey` got its missing resource key. Checked locally against the read-only database: the person form with its rules (also `emailaddresses`, `locoaddresses`) and the rights for a global administrator, a new person and one for a group, an invalid POST with the server's localised messages, a valid POST reaching the update (refused by the read-only login), the user settings form with an invalid POST, and the password reset steps when signed out. **Still to check in a browser:** a real save as a country administrator and as the person themselves (rights and country disabled), adding a person to a group, unlocking a user, saving the user settings, and a password reset mail.

**Step 3.6, read-only pages that were still interactive (1.15.27, 2026-11-20).** Country statistics, an external station's freight customers, a station's page, a meeting's page and its layouts have only text and links, so they are static now, with a back link where they had a heading (to the external stations, the stations list and the meeting). The empty placeholder `Users/Activity` (only a heading, no links to it) is deleted. A hosting test used a meeting's page as its interactive example; it now uses the registration page. Note: these pages (and the registration page) have no `[Authorize]`; their services decide what an anonymous visitor sees, unchanged. Checked locally against the read-only database: all five pages render without a circuit.

**Step 3.6, groups, part 2 (1.15.26, 2026-11-20).** `Groups/AddMember.razor` and `EditMember.razor` post `GroupMemberFormData` (`App/Forms/Groups`; the add form now has the meeting administrator right too); `GroupMemberValidator` is deleted; all group pages are now static. `AppSearchPerson` works in a static form: its hidden input gets the field's `Name` and is posted, `SelectedName` shows the chosen person again after a POST, and on a static page the field message is the bound value's (a boxed `ValidationFor` lost the field name, so the browser couldn't place its message). The search country is a GET form (`ListboxForm`, `?country=`), initially the group's; LocalStorage is gone from these pages. The member's layout modules: each table is one POST form whose Add or Remove buttons post the module id (`AppButton` `Name`/`Value`), since a page can't have two forms with the same name. Only the group's member administrators get the pages, and the member must belong to the group in the address. Checked locally against the read-only database: the search with the group's and another country, an invalid POST (no person) with the message at the field, the edit form with the rights and both module tables, and a member opened under another group (no form). **Still to check in a browser:** adding a member with the search, saving rights, adding and removing a layout module.

**Step 3.6, groups, part 1 (1.15.25, 2026-11-20).** `Groups/Edit.razor` posts `GroupFormData` (`App/Forms/Groups`), and `Groups/Members.razor` is static with Remove as `?remove={id}` and a POST confirmation; `GroupValidator` is deleted. Part 2 (1.15.26): the add member page (person search) and the edit member page (layout modules). **Security (found in the services):** `GroupService.SaveAsync` allowed `MaySave()`, true for any user who wasn't read-only, so anyone could change any group (the page's Admin policy was the only guard); `AddMemberAsync` used the extension `IsGroupMemberAdministrator(members)`, whose first condition (`IsAuthorisedInCountry(principal.CountryId())`) is always true, so anyone could add members to any group (that extension and `IsGroupDataAdministrator` are deleted); `SaveMemberAsync` checked the posted group but updated the member by id, so a member of another group could be changed or moved; `GroupLayoutModuleService.AddModule` and `RemoveModule` only required a signed-in user. Now one rule, `MayAdministerGroupMembersAsync` (`Services/Extensions/GroupPermissionExtensions.cs`): a global administrator, a country administrator in the group's country, or one of its group administrators, never a read-only user; used to add, change and remove members (removing needed a data administrator, but group administrators saw Remove) and for layout modules, whose module must be owned by a member of the group. **Who edits a group (decided 2026-11-20):** global administrators, country administrators in its country, and its group and data administrators (the groups list already showed them Edit, but the page's Admin policy refused them); only a global administrator changes the country, and only global and country administrators the domain, since the domain decides whose modules the members see. A new group: global administrators, or country administrators in their own country. `AppInputSelectText` works in static forms (name, field message, empty "Select" value) and `TextboxItem` has an optional value, for the category (a resource key shown translated). Checked locally against the read-only database: the form with the stored values, a new group, the members list with Remove, the confirmation, and an invalid POST with the server's messages. **Still to check in a browser:** saving a group as a group administrator and as a country administrator, and removing a member.

**Step 3.6, module standards and end profiles (1.15.24, 2026-11-20).** The four pages are static: the two lists (only text and links) and the forms `ModuleStandards/Edit.razor` (`ModuleStandardFormData`) and `EndProfileEdit.razor` (`ModuleEndProfileFormData`, both in `App/Forms/ModuleStandards`). **Security:** `ModuleStandardService.SaveAsync` only required a user who wasn't read-only (`MaySave`), and the form's policy let country administrators open it, although only global administrators saw Edit; module standards are shared by all countries, so now only global administrators save them and get the forms, as the end profiles already were (`IsGlobalOrCountryAdministrator()` without a country). Corrected when saving (`CorrectInput`): the texts as typed, trimmed, empty optional ones as null; a gauge of 0 as empty. **The text theme `MainTheme` is obsolete (decided 2026-11-20):** the theme dropdown (`MainThemeId`) replaced it, and no page shows it; the C# property is removed (and the unused query `StationCustomerService.GetGetCustomerCargoAsync` that read it). **Done the same day:** the waybill views (`StationStandard`, `ModuleCustomerCargo`, `ShadowYardCustomerCargo`, `ExternalCustomerCargo`, `GroupCustomerCargo`, and through them `ConsumerCustomerCargo` and `SupplierCustomerCargo`) give `MainThemeId` (2 for US, otherwise 1, as a missing text theme counted as "EUROPE"), the procedures `AddGeneratedModuleWaybills` and `AddGeneratedShadowYardWaybills` match on it, and the column is dropped; published after 1.15.24 was deployed, and checked in production with the read-only login (the views have `MainThemeId` and return rows; the procedures' source isn't visible to that login). **MMM/H0n3:** standard 7 had `MainTheme` "US" but `MainThemeId` 1 (Europe). Its norm (smalsparigt.org, "Modulnorm för svenskt smalspår i H0n3", v0.92) models Swedish 891 mm narrow gauge with Swedish scenery and MMM's end widths, and its 4 modules are Swedish: Europe is right. Only one station has it as its primary module (Rö Station 1958), without freight customers, so no waybills were affected. H0n3 is not only American 3 ft. The short name no longer needs two characters. `Wheelset` and `AcceptedNorm` got their missing resource keys (the labels showed the key). `ModuleEndProfileService` disposes its contexts. The two validators are deleted. Checked locally against the read-only database: both lists with Edit for a global administrator, both forms with their values, an invalid POST with the server's messages, and a valid POST reaching the update (refused by the read-only login). **Still to check in a browser:** a real save of each.

**Text corrections are declarative (1.15.19, decided 2026-11-20).** Tellurian.Utilities 2.2.0: each field in `EntityCorrectionExtensions` is one `Corrected(TextCase, TextCleanup)`; the casing names say what happens (`Capitalized` lowers the rest, `Sentence` keeps abbreviations, `InitialCapital` changes only the first letter, the former `FirstLetter`). Casing that depends on a country's language is declared per language in `AppLanguages` (`AppLanguage` derives from Tellurian.Localization's `Language`; the two packages don't reference each other): `Casings = { [TextKinds.StationSignature] = TextCase.UpperCase }`; the station's country is its region's, or else the user's. `_CASING` is replaced by `CapitalizesNouns`. New kinds of text get a `TextKinds` constant and a rule per language.

**Year periods (decided 2026-11-19):** a period is a from year and an upto year, both optional; **both empty means no time limit** (the most common case in production: for example 3016 of 3114 cargo flows), so "at least one year" is not required anywhere. An empty from is open backwards, an empty upto open forwards. **Upto is inclusive**, as users assume; the SQL already compares inclusively (`<=`/`>=`, open ends as 0 and 9999) and nothing adds or subtracts a year, so nothing changes there. Valid: each year in `[Range(1900, 2100)]` (vehicle manufacture year from 1850), and **from ≤ upto** (equal is one year). Corrected when saving: 0 or negative becomes empty (two cargo flows have 0 and −1), reversed years are swapped. Implementation: a `YearPeriod` value type in Data (`IsValid`, `Contains`, `Overlaps`, tested at the boundary years), the pair rule in `IValidatableObject` on the form model (server; each year's range in the browser), and a shared `AppYearPeriod` component with a hint text, used by the forms with periods: Cargo, StationCustomer and ExternalStationCustomer (opened/closed) and their cargo flows, ExternalStation, Layout, Module, Vehicle, Operator and VehicleOperator. What remains our own after step 3.5: `[OrdinaryText]`, `[LocoAddresses]`, `[EmailAddresses]`, the station's region rule (`IValidatableObject`: required unless a shadow station), the year period rule, and the database rules.

**Step 3.3, list pages (2026-11-17):** done: Cargo types (1.15.3); Persons and User administration (1.15.4); Regions, Groups and External stations (1.15.5); Modules, Vehicles and My vehicles (admin list moved to `/vehicles/admin` so the menu doesn't light up both), Throttles (Validate and Delete as POST forms), Freight customers (now a QuickGrid) and Meetings (1.15.6). My modules, a person's modules and a group's modules, the pages that share `ModulesList` (Clone as a POST form; the short owner lists keep `TableTemplate`, without filters; a person's modules in a group go back to the group's members) (1.15.7). Stations, a person's stations and a group's stations, the pages that share `StationsList` (only links, so nothing else changed; a person's stations now require sign-in, as the other lists) (1.15.8). My meetings (only text and links; 1.15.9). A station's and an external station's freight customers (only text and links; the station's back arrow goes to the owner's modules list); about 2.5 s in development (nine queries in a row against the remote database), so measure them in Application Insights before adding streaming. `BlazorDisableThrowNavigationException` (App.csproj): a redirect from a static page threw `NavigationException`, which was also logged as an unobserved task exception (Critical); every `NavigateTo` on a static page is now followed by `return` or is the last statement, and a test checks the switch in the app's runtime configuration. Also in 1.15.11: the filter fields say "Enter search value" (placeholder and tooltip, `FilterColumn`); the external station customers page shows Add and Edit (its `MayEdit` was always false); the lookup lists (cargo types, directions, units, ready times, packaging units, operating days) are kept in memory for an hour (`ReferenceDataCache`, `AddMemoryCache`), so the freight customer pages make four round trips instead of ten; a saved or deleted cargo type clears its entry. **All list pages are static: step 3.3 is done (1.15.11, 2026-11-18).** The back arrow's fallback without history is a full page load (`PageHistory.NavigateBack`): the interactive router would otherwise handle an address that a static page only redirects from (the shared `VehiclesList` reads its filter from the query string itself), where Delete is a link to `?delete={id}` that shows a confirmation with a POST form (antiforgery) instead of a modal dialog; the result of a POST is a one-time message (`SetFlashMessage`, a cookie read by `FlashMessage` in the layout, a pop-up that fades out), never a query parameter, since QuickGrid's sort and page links would carry it. Groups also get Delete (no members, modules, meetings or layouts). Sortable columns show a faint up-down arrow (site.css). A list chosen by country uses `ListboxForm` (a GET form, the static `ListboxSelector`) to `?country=`, which redirects to the country's address; Unlock and the test mail as POST forms (antiforgery) with a redirect; the person's account status as `PersonStatusIcon` (`PersonUserStatus`, tested). **The pattern for the next list pages:** `[ExcludeFromInteractiveRouting]`; the filter values as `[SupplyParameterFromQuery]` properties; an empty GET form (`id`, `data-auto-submit`, `data-enhance`) with the current `sort`/`direction` as hidden fields, a visually hidden submit button (Enter without JavaScript); "Clear filter" as a link in the Actions column header (`HeaderTemplate`); column titles aligned at the top; the filter fields in the column headers with `FilterColumn` (QuickGrid's `ColumnOptions` pop-up still needs a circuit in .NET 11), joined to the form by its id; `wwwroot/js/filter-form.js` filters as the user types (0.4 s pause), keeps focus and caret and puts back text typed during the request; the filtering in a testable filter class; `Virtualize` and LocalStorage removed. QuickGrid pages and sorts by URL (`page`, `sort` with the column's localised title, `direction`). `PageHeading` has a static help toggle and a `BackHref`; an interactive page reached from a static list falls back to `BackHref` (back arrow) and to the list after save, since its new circuit has no history. The about 3 s load when going from a static page to an interactive one is only in development (a new circuit, and the claims lookup for each of its requests against the remote database); **in production (1.15.3) it is almost instant, so claims are not cached** (decided 2026-11-17).

### Stage 4 EF Core migrations
| # | Step | Verification | Chapter |
|---|---|---|---|
| 4.1 ✅ | Complete the EF model (types, lengths, indexes, defaults, delete behaviours), with no schema change | A database created from the model is identical to production in schema compare | D.3 B |
| 4.2 ⏸ | Baseline migration (marked as applied in production) + an idempotent script or bundle in the release pipeline. The DACPAC is no longer published. | The pipeline runs the empty migration step without errors | D.3 B |
| 4.3 ⏸ | First real schema change via a migration. Retire `Database.sqlproj` and update `CLAUDE.md` and `Overview.md`. | The migration is reviewed by hand, deployed before the app in the same release | D.3 B |

**Decided 2026-11-23:** 4.1 is done now; **4.2 and 4.3 are deferred** until a thorough comparison of EF Core migrations with the SQL project (DACPAC, also as SDK-style `Microsoft.Build.Sql`) and any other viable alternative (for example script-based migration tools) has been made and a choice documented in chapter D.3. **Stage 5 comes next after 4.1.** A complete EF model is useful whatever the choice: it is what the code relies on, and it can be compared with the SQL project.

**Step 4.1, the mappings (2026-11-23):** every entity now has its `Map<Entity>()` in its own file; the last seven (`Person`, `Property`, `Scale`, `Station`, `StationCustomer`, `StationTrack`, `User`) moved out of `_ModulesDbContext.cs`, which only calls the map methods. The model's debug view and the generated create script (`GenerateCreateScript`) were identical before and after the move.

**Step 4.1, the model matches the SQL project (2026-11-23):** `DatabaseSchemaTests` (Data.Tests) reads the `CREATE TABLE` files with Microsoft's T-SQL parser (ScriptDom, no database) and compares them with the EF relational model: columns (type, length, nullability, identity, default), primary keys, foreign keys with their delete action, unique constraints and indexes, indexes (with `INCLUDE` and filter) and check constraints; constraint names are not compared. It runs in CI, so a change to one side only fails the build. To get there, with no change in behaviour (all 44 tables queried in production through the new model):
- Defaults: `HasDatabaseDefault(sql)` (`Data/Extensions`) is `HasDefaultValueSql(...).ValueGeneratedNever()`, so EF still writes the value on insert (a `false` is not replaced by a `DEFAULT 1`).
- Columns the app doesn't use are shadow properties (`Property<T>("Name")`), so the classes don't change; four of them are foreign keys (`Layout.PrimaryOperationCountryId`, `Layout.StartWeekdayId`, `LayoutStation.PartOfOtherLayoutStationId`, `StationCustomerCargo.OperatorId`).
- Delete actions: where the database has NO ACTION (the cascade triggers do the deleting) and EF had `Cascade`, it is `ClientCascade`, which keeps EF's behaviour for tracked entities. The SQLite test database turns these into cascades (`CascadeTriggersModelCustomizer`), standing in for the triggers.
- EF's foreign key index convention is removed; the indexes are declared as in the SQL project, with their names.
- Lookup tables without `IDENTITY` (`CargoDirection`, `CargoReadyTime`, `CargoUnit`, `GroupDomain`, `NHM`, `VehicleFeature`, `VehicleInteroperability`) are `ValueGeneratedNever`.
- Removed: the unused entities `CargoRelation` and `Operator` (no such tables), the Cargo → NHM relationship (NHM code 0 means none, so the database has no foreign key) and an EF-only unique index on `Property`. `ListboxItem` has no table (read with `FromSqlRaw`). `VehicleOperator.LastYearInOperation` is mapped to the column `FinalYearInOperation`; before, a query on the entity would have failed.
- **Schema changes** (production data checked, none violates them): `Cargo.NHMCode` and `CargoUnit.IsBearer` NOT NULL (as the entities' types already assume), and the foreign keys `Vehicle.TractionFeatureId`, `StationCustomerCargo.PackageUnitId` and `.QuantityUnitId`, which the entities navigate.
- 18 tables had no entity, since nothing used them (no code, view or procedure). 13 are removed (step 5.8); 5 are kept and listed in the test: `VehicleProvider` with `TimetabledVehicle` and `Timetable`, `MeetingPurchaseableItem` and `MeetingParticipantPurchasedItem`.

Groundwork for 4.1 and 3.4 (2026-11-14, not released on its own): the `Region` fluent mapping moved from `_ModulesDbContext.cs` to `MapRegion()` in `Data/Region.cs`, the template for the other entities. It now has the index and constraint names, and `RepresentativeExternalStation` is mapped `WithMany()` since the database has no unique index on that column. The Region form model and its mapping extensions moved to `App/Forms/Regions/`; no page uses them yet.

### Stage 5: database logic to code (still SQL Server + DACPAC)
| # | Step | Verification | Chapter |
|---|---|---|---|
| 5.0 ✅ | Evaluate a disposable test database for integration tests: SQL Server in a container built from `Database.sqlproj`, started by Aspire (AppHost + ServiceDefaults) or by Testcontainers alone. Decide which, and whether it also runs in CI. Prerequisite for the golden-master tests in 5.1. **Done 2026-11-23:** neither; a database with a unique name on LocalDB locally and on a service container in CI, the schema deployed with DacFx (chapter H.4). | A test creates the database, inserts known data and runs a stored procedure; decision documented in chapter H | H |
| 5.1 ✅ | Document the waybill rules (`System Design Documents/Waybills.md`) and add golden-master tests against the current procedures. No production change. **Done 2026-11-23:** `Waybills.md` describes today's behaviour, its defects and the differences from the decided rules (`Creations of waybills.md`). `GoldenMaster/WaybillGoldenMasterTests` (Database.Tests) runs the generation procedures, `GetStationCustomerWaybills`, `GetLayoutWaybills2`, `GetGroupWaybills` and `GetEmptyWagonOrders` on a test world (`WaybillScenario.sql`, explicit ids) and compares the results with approved files (`GoldenMaster/Approved`); a difference is written as a git-ignored `.received.txt`. | The tests run green against the current implementation | D.5 |
| 5.2 ✅ | `GetStationCustomerWaybills` → `WaybillGenerator` + LINQ (the old procedure is kept). **Code done 2026-11-23:** `StationWaybillGenerator` and `CargoFlowQueries` (Services/Waybills); `WaybillService.GetStationCustomerWaybillsAsync` uses them. On the test world the `Waybill` objects are identical to those from the procedure (`StationWaybillGeneratorTests` in Database.Tests, approved `StationWaybillObjects`), plus unit tests of the rules (Services.Tests). Compared with the views for all 148 stations with waybills in production (`ProductionStationWaybillComparison`, read only, run by hand with `RUN_PRODUCTION_COMPARISON=1`): 5,083 identical, 12 only from the views, all false matches of the views' mixed id spaces (Waybills.md), so those disappear from the printouts. | Golden master identical, unit tests, station waybills printed and compared in the browser | D.5 |
| 5.3 | Drop the six waybill views and `GetStationCustomerWaybills` in the database. **Removed from the SQL project 2026-11-24:** the procedure, the six views and the two unions they used (`SupplierCustomerCargo`, `ConsumerCustomerCargo`); the base views stay for the generation procedures and `GetEmptyWagonOrders`. `dbo/Scripts/DropStationWaybillViews.sql` drops them in production if publishing doesn't. The tests against the procedure are removed; the approved `StationWaybillObjects` (code) is the reference. | Publish the DACPAC, smoke test | D.5 |
| 5.4 | `GetLayoutWaybills2` and `GetGroupWaybills` → code (then drop them in the next step) | Golden master, layout and group waybills in the browser | D.5 |
| 5.5 | `AddGenerated*Waybills` and `GetEmptyWagonOrders` → code (then drop them in the next step). **Also, decided 2026-11-23:** generating removes the waybills that no longer match, on both sides (Creations of waybills.md); until then they are only deleted with their cargo flow or customer. | Golden master on the generated rows, empty-wagon orders in the browser | D.5 |
| 5.6 | Remaining `SqlCommand`/raw SQL (`ModuleService`, `ModuleOwnershipService`, `LayoutService`, `ExternalStationService`) → EF, a few per release. **2026-11-24:** `ModuleService`, `ModuleOwnershipService` and `ExternalStationService` have none left; `LayoutService` still calls `GetAvailableModules`, `GetBorrowableModules` and `RegisteredModules` (the waybill and empty-wagon calls belong to 5.4 and 5.5) | Tests per method, affected pages in the browser | D.3 A |
| 5.7 | Cascade triggers → explicit deletes in the services, **one aggregate per release** (then drop the trigger in the next step). Also the `ModuleOwnership` triggers, which add a group-owned module to the group's layout modules: they read `INSERTED`/`DELETED` as single values, so an insert or update of several rows in one statement fails (found in 5.1). | Tests that delete a parent and check its children | D.3 A |
| 5.8 | Remove the unused database objects. **Tables and columns decided 2026-11-23, already removed from the SQL project and the EF model** (the definitions describe the database after the change): 13 timetabling tables (`DriverDuty`, `DriverDutyScheduleLocoPart`, `LayoutStationTrack`, `ModuleOnTimetableTrackStretch`, `Schedule`, `ScheduleTrainPart`, `TimetableStretch`, `TimetableStretchTrackStretch`, `TrackStretch`, `Train`, `TrainCategory`, `TrainStationCall`, `VehicleSchedule`; all empty), the unused `LayoutStation` columns (handled in Module Draw and Timetable Planner) and also its operating settings `IsManned`, `HideMeetingTrains`, `HidePassingTrains`, `PrintTrainStartLabels`, `PrintOnlyFirstTrainStartLabel` and `Difficulty` (Timetable Planner; removed from the layout station form too), the unused `Layout` columns (`StartHour`, `EndHour`, `StartWeekdayId`, `PrimaryOperationCountryId`, `FontFamily`, `GeneralInstructionsMarkdown`: Timetable Planner), `MeetingParticipant.ArrivalTime` (replaced by `LatestArrivalTime`), `Region.IsCargoHub` (also out of the three customer cargo views, where nothing read it), `Module.CatenaryDescription` (replaced by `OverheadLineFeature`) and `NHM.MaxId`. The released app read none of these columns except the six `LayoutStation` operating settings, which the user dropped in production before the app release that removes them (2026-11-23, at night; the layout station pages failed until that release). The DACPAC refuses to drop tables and columns with data, so those are dropped by hand in SQL Server Management Studio. Left for the step: other unused objects (views, procedures); among them the 13 list views `ListBasicDay`, `ListCargoDirection`, `ListCargoPackagingUnit`, `ListCargoReadyTime`, `ListCargoUnit`, `ListCountry`, `ListExternalStation`, `ListExternalStationCustomer`, `ListOperatingDay`, `ListRegion`, `ListStation`, `ListStationCustomer` and `ListUntimedCargoReadyTime`, which exist only in production (not in the SQL project) and which the code no longer reads (the last one, `ListExternalStation`, replaced by LINQ in 1.17.3) | Publish, smoke test; `DatabaseSchemaTests` green | D.5 |

| 5.9 | DATETIMEOFFSET analysis (read-only, can be done any time) | Conclusion documented in D.4 | D.4 |

**Kept, not used by the app yet (decided 2026-11-23):** the columns `Vehicle.ModelImage`, `.VehicleType`, `.EnginePowerUnit`, `StationCustomerCargo.OperatorId`, `.EmptyReturn`, `.MatchReturn`, `Group.ApiKey`, `Country.TimeZoneName`, `CargoDirection.IsInternational`, `VehicleOperator.ApprovedByPersonId` and `.ApprovedDateTime` (shadow properties), and the tables `Timetable`, `TimetabledVehicle` and `VehicleProvider` (no entity, listed in `DatabaseSchemaTests`). `MeetingPurchaseableItem` and `MeetingParticipantPurchasedItem` got their entities on 2026-12-07, redesigned while empty: the items a meeting's organisers offer its participants, and the participants' orders. Not decided: `Vehicle.SellingPrice`.


### Stage 6: PostgreSQL (optional, decided later)
Only once stages 3 and 5 are done. See chapter D.3, phase C. This is planned as its own project with a rehearsed data migration.

**Order between stages:** 1 → 2 must come first, and 1B should come before step 1.2. Stage 2B should come before stage 3, so the new forms (3.4–3.6) get their texts from one place. Stage 2C should also come before stage 3, so the SSR releases can be observed in Application Insights. Stages 3 and 4 are independent of each other and can alternate, but only **one step per release**. Stage 5 comes after stage 3, so fewer SQL objects have to go into the baseline. **Current order (decided 2026-11-23):** 4.1 → stage 5 → the comparison of schema tools → 4.2 and 4.3, or their replacement.

---

## A. Replace deprecated and legacy packages (do first)

These must be gone before the .NET 11 upgrade. `dotnet list package --deprecated` marks the three Blazored packages as **Legacy** (no longer maintained).

### A.1 Blazored.Toast (Legacy): about 55 call sites

Usage:
- `<BlazoredToasts>` in `App/Shared/MainLayout.razor`
- `AddBlazoredToast()` in `App/Program.cs`
- `App/Extensions/ToastServiceExtensions.cs` (`ShowSuccessOrFailure`, about 51 calls)
- Direct calls: `ShowError` (2), `ShowNotFound` (2, an extension method), `ShowWarning` (1)

Options:
- **A. Write our own (recommended).** Add a small `INotificationService` and a `<Notifications />` component rendered in `MainLayout`. The component uses Bootstrap toast markup and FontAwesome icons and is roughly 100–150 lines. Almost all calls already go through our own extension methods, so most call sites only need a `using` change.
- B. Another toast package. Not recommended, since a package adds a dependency for very little code.

**Design for SSR (see chapter C).** With static SSR there is no live connection to push a toast through. A message must survive the POST → redirect → GET cycle: it's written to TempData during the POST and shown on the next page. .NET 11 supports TempData in static SSR. Design the service so that it works this way in static SSR and shows the message directly in interactive components.

Tasks:
- [x] Define `INotificationService` (`ShowSuccess`, `ShowError`, `ShowWarning`, `ShowInfo`), in `App/Notifications`. Implemented for interactive pages (scoped per circuit, timer via `TimeProvider`). **The TempData-backed implementation for SSR is postponed to stage 3**, when the first page becomes static SSR; the interface is ready for it.
- [x] Create the notification component `Components/NotificationArea.razor`: same look, position and 2 s timeout as before, cleared on navigation. (Auto-hide without SignalR comes with the SSR implementation in stage 3.)
- [x] Re-point `ToastServiceExtensions` to the new service and rename it (`NotificationServiceExtensions`). All 48 pages and components inject `INotificationService`.
- [x] Remove the `Blazored.Toast` usings from `_Imports.razor` and the commented-out CSS link in `_Host.cshtml`. Package removed.

### A.2 Blazored.Typeahead (Legacy): 2 usages

Usage: `App/AppSearchPerson.razor` and `App/Pages/Groups/AddMember.razor`. Both are a person search with `SearchMethod`, `ConvertMethod`, `SelectedTemplate` and `ResultTemplate`. There is also a CSS and a JS include in `_Host.cshtml`.

Options:
- **A. Make it work without SignalR (recommended, fits chapter C).** Use an `<input list="…">` with an HTML `<datalist>`, filled by a small `fetch()` call to a JSON endpoint (for example `GET api/persons/search?q=`). The selected person id goes in a hidden field that is posted with the form. This needs no circuit.
- B. Our own interactive `PersonSearch` component: an input with debounce and a dropdown list. This keeps an interactive island (SignalR) on these two pages and needs keyboard-navigation work for accessibility.
- ~~Blazorise `Autocomplete`~~: Blazorise isn't actually used (see A.7), so it isn't worth keeping just for this.

Tasks:
- [x] Make `AddMember.razor` reuse `AppSearchPerson.razor` instead of duplicating the markup, so only one component needs replacing. (`AppSearchPerson` was unused; it now has `@bind-Value`, reloads when `CountryId` changes, and shows the validation message. Released as 1.13.8.)
- [x] Add a person search endpoint with authorisation, since person data is personal information. Limit the number of results and require a minimum query length. → `GET /app/persons/search` (max 10 results, at least 3 characters). Convention: `/app/...` endpoints are for the app's own browser calls (sign-in cookie, `User` policy, GET only, filtered to what the user may see); `/api/...` stays the public API with API keys.
- [x] Replace the typeahead in `AppSearchPerson.razor`: `<input list>` + `<datalist>` filled by `wwwroot/js/person-search.js`; the selected id goes to a hidden input (Blazor handles its change event now, an SSR form will post it).
- [x] Remove the `blazored-typeahead.css` and `blazored-typeahead.js` includes from `_Host.cshtml`. Package removed.
- [x] Check in the browser: keyboard selection, clearing, the minimum length and the dropdown style. *(replaced: in production since 1.13.8, and the group member form moved to static SSR in step 3.6)*

### A.3 Blazored.FluentValidation (Legacy): 4 usages

Usage: `<FluentValidationValidator />` in `Components/EditTemplate.razor`, `Pages/Groups/AddMember.razor`, `Pages/Groups/Edit.razor` and `Pages/ModuleStandards/Edit.razor`. The validators are in `App/Validators`: 23 validators plus `ValidatorsExtensions.cs`, written with FluentValidation, which is itself actively maintained.

> **Decided (see C.3): replace with DataAnnotations on separate form models.** Option A below is not needed. Blazored.FluentValidation is removed form by form as each form is converted (C.3/C.4).

Options:
- **A. Write our own `FluentValidationValidator` component (stopgap).** In static SSR it validates on the server after submit, with no browser-side validation. It's a small component that:
  - takes the cascading `EditContext`
  - resolves `IValidator<T>` from DI, or uses a validator found by convention
  - hooks `OnValidationRequested` and `OnFieldChanged`
  - maps `ValidationFailure.PropertyName` to a `FieldIdentifier` (including nested paths)
  - writes into a `ValidationMessageStore`

  That is about 100 lines. In .NET 11 it can use the new async validation hooks (`ValidationRequestedEventArgs.AddAsyncValidator`, `EditContext.RegisterAsyncFieldValidator`) and call `ValidateAsync`. The framework then handles cancellation and the pending state for us.
- **B. Migrate to DataAnnotations.** See chapter C.3 for details.

Tasks (option A, *not needed*: DataAnnotations were chosen, C.3):
- ~~Find out how validators are registered and resolved today (DI assembly scan or Blazored's convention lookup).~~
- ~~Implement the component in `App/Components`, keeping the same name so pages don't change.~~
- ~~Add unit tests for mapping property paths to fields.~~
- [x] Remove the `Blazored.FluentValidation` package and using (2026-11-21).

### A.4 Microsoft.Azure.SignalR (Deprecated: "use >= 1.33.1")

- [x] Update to 1.33.1 or later. This is an in-place update, not a replacement.

### A.5 Blazored.LocalStorage (not flagged, but same unmaintained family): 19 calls in 9 files

It isn't deprecated, but local storage is reached through JS interop, which needs a live circuit. It doesn't work in static SSR (chapter C), so it has to go anyway. Today it stores list filters and selections (`ListboxSelector`, the `Index.razor` pages, vehicle lists).

- **Recommended:** move list state into the URL query string, for example `?country=SE&owner=me`. Filters become GET forms, and QuickGrid's .NET 11 URL-based paging and sorting fits in. Links become shareable and the back button works. Remembered defaults across visits can be kept in a cookie or in user settings in the database.
- ~~`ProtectedLocalStorage`~~: it also uses JS interop and a circuit, so it doesn't fit SSR.
- [x] Map each LocalStorage key to its query string or cookie replacement. *(replaced: done in step 3.3, the package is removed)*

### A.6 Security advisories in transitive packages

- [x] `Microsoft.OpenApi` 2.0.0 (GHSA-v5pm-xwqc-g5wc). Resolved in step 1.1: the 10.0.x packages now pull in 2.13.0. This comes from `Microsoft.AspNetCore.OpenApi` and Swashbuckle. .NET 11 moves to `Microsoft.OpenApi` 3.x (see B.4).
- [x] `System.Security.Cryptography.Pkcs` 9.0.13 (GHSA-846f-f764-76mx). Resolved in step 1.1 by package updates (now 10.0.13), no direct reference needed.

---

### A.7 Blazorise: referenced but unused

`Blazorise.Bootstrap`, `Blazorise.Components` and `Blazorise.Icons.FontAwesome` are referenced in `App.csproj`, but no `.razor`, `.cs` or `.cshtml` file uses them. The UI uses our own `App*` components on plain Bootstrap.

- [x] Remove the three package references and check that the FontAwesome CSS is loaded some other way.
- [x] Update CLAUDE.md (it says the front end uses Blazorise).

## B. Upgrade to .NET 11

### B.1 Mechanics
- [x] `Directory.Build.props`: change `TargetFramework` to `net11.0`.
- [x] `global.json`: no SDK pin (CI uses `dotnet-version: 11.0.x`).
- [x] Update all `Microsoft.*` 10.0.x packages to 11.0.x (the full list is in the outdated-packages report).
- [x] Update the remaining third-party packages: Swashbuckle 11 (the others were already current; Blazorise was removed in 1.1).
- [ ] Read through the official migration guide and the breaking changes: https://learn.microsoft.com/aspnet/core/migration/100-to-110 (not done yet; build, tests and a local run work).
- [x] Update the Azure App Service runtime stack to .NET 11. **But** Windows App Service only had a *preview* of .NET 11, so 1.14.0 (built for the released runtime) failed to start: HTTP 500.31 "ANCM Failed to Find Native Dependencies". Since 1.14.1 the workflow publishes **self-contained for win-x86** (the Free plan runs 32-bit), about 170 MB.
- [x] ~~When the released .NET 11 runtime is installed on Windows App Service, go back to framework-dependent publishing.~~ **Decided 2026-11-15: stay self-contained.** We choose when to move to a new .NET version, production runs exactly what CI tested, and no platform add-ons are injected (the App Service features that need framework-dependent apps, file logging, the codeless Application Insights agent and the extension-based Profiler, aren't used; see 2C). The cost: **runtime security patches reach production only when we deploy**, and deploys are about 170 MB.
- **Patch routine (ongoing):** a release after each monthly .NET patch day (the second Tuesday), a `- Maintenance update.` if nothing else changed. CI installs the latest `11.0.x` SDK, so the release gets the latest runtime. The daily agent (2C.6) reminds with an issue when a runtime patch is out and not yet deployed.
- Lesson for the next upgrade: check the runtime actually installed on the App Service (not just the stack name), or publish self-contained from the start.

- [x] New .NET 11 Blazor analyser warnings (16), left for a separate step: BL0012 unnecessary `StateHasChanged` (12), BL0010/BL0016 JS interop should use `InvokeVoidAsync` and be wrapped in try/catch (4). *(replaced: gone with stage 3; no BL warnings in the build, 2026-11-24)*

### B.2 Move to the Blazor Web App hosting model (prerequisite for most new features)

The app still uses the .NET 5–7 style: `AddServerSideBlazor()`, `MapBlazorHub()`, `_Host.cshtml` and `AddRazorPages()`. Several .NET 8–11 features only work with `AddRazorComponents().AddInteractiveServerComponents()` and `MapRazorComponents<App>().AddInteractiveServerRenderMode()`.

- [x] Replace `_Host.cshtml` with an `App.razor` root component, using `<HeadOutlet>` and `<Routes>`. (`<base href="/" />` kept; the site runs at the root.) `App` renders the document per request: culture cookie and antiforgery token, as `_Host.cshtml` did. `MapStaticAssets()` serves `_framework/blazor.web.js`; `UseStaticFiles` still serves `wwwroot`.
- [x] To begin with, set a global interactive render mode (`InteractiveServer`, **without prerendering**, as the old `render-mode="Server"`) on `<Routes>` so existing pages behave the same. A catch-all page (`Pages/NotFound.razor`, `{*path:nonfile}`) replaces `MapFallbackToPage`, so unknown addresses still show "nothing to display". This is a temporary step. Chapter C then moves pages to static SSR one by one, which requires switching to per-page render modes.
- [x] Move the SignalR options (`KeepAliveInterval`, timeouts) and the Azure SignalR setup. (Unchanged: `AddSignalR(...).AddAzureSignalR(...)` in production; the circuit options moved to `AddInteractiveServerComponents`.) Use the new `ConfigureConnection` on `AddInteractiveServerRenderMode` for connection options.
- [x] Check how cookie authentication, `ApplicationClaimsTransformation` and the API user middleware work with the new pipeline. (The API key is a filter since 2.1B; login, logout and claims checked in the browser against production, read-only.)
- [x] Check whether anything still needs Razor Pages, then remove `AddRazorPages()`. (Login 2.2A, Documents 2.2B, Error 1.14.6 and Logout became endpoints; Closed was unused.)
- [x] In .NET 11, antiforgery protection is automatic, so `UseAntiforgery()` is optional. (Kept: the login endpoint relies on it.)

### B.3 New .NET 11 Blazor features worth considering

| Feature | Relevance here | Notes |
|---|---|---|
| **QuickGrid URL-based pagination and sort** (`?page=2&sort=Name`) | High: 7 pages use `QuickGrid` | Shareable links and working back/forward. Could replace part of our LocalStorage-based list state. `QueryParameterNameOptions` prevents name clashes. |
| **Async form validation** (`AddAsyncValidator`, `RegisterAsyncFieldValidator`, `IsValidationPending`) | High: 10 files with `EditForm` | Fits the custom FluentValidation component (A.3), and could check uniqueness against the database (for example duplicate names). |
| **Blazor Server circuits update after authentication refresh** | Medium | Changed roles or claims show up without a reconnect. Check this against `ApplicationClaimsTransformation`. |
| **Automatic circuit pause on tab inactivity** (`Microsoft.AspNetCore.Components.Server.AutoPause`) | Medium | Saves server memory and Azure SignalR connections. Requires 2.2. |
| **Server-triggered circuit pause** (`Circuit.RequestCircuitPauseAsync`) | Medium | Lets clients pause gracefully during deploys and restarts. |
| **Built-in validation localisation** (`AddLocalization` + `AddValidation`) | Low–medium | Only applies to DataAnnotations. We use FluentValidation with `Validators.*.resx`, so this matters only if we move away from FluentValidation. |
| **`DisplayName` component** with `[Display]` | Low–medium | Labels currently come from resx lookups. `[Display(ResourceType=…)]` on model properties could make labels and headers consistent. No `[Display]` attributes are used today. |
| **`NavigateTo` / `NavLink` with `RelativeToCurrentUri`** | Low | Small convenience. |
| **`Virtualize` improvements and CSP-friendly spacers** | Low | `Virtualize` isn't used directly. QuickGrid's `Virtualize="true"` now supports `InitialItemIndex` and `ScrollToItemAsync`. |
| **Client-side validation in static SSR** | **High** (chapter C) | DataAnnotations rules run in the browser and again on the server. |
| **TempData and `[SupplyParameterFromSession]` in static SSR** | **High** (chapter C) | Messages after redirect (replacing toasts) and multi-step forms. |
| **`CacheView`** | Medium (chapter C) | Caches expensive, mostly static parts of SSR pages, for example the Markdown help pages and public lists. |
| **`EnvironmentView` component** | Low | Could replace manual `IsDevelopment` checks in markup. |

### B.4 OpenAPI (breaking)
- [x] `Microsoft.AspNetCore.OpenApi` 11 uses `Microsoft.OpenApi` 3.x (OpenAPI 3.2 by default), which has breaking API changes. Check the document transformers in `Program.cs` and that Swashbuckle UI 11 still works. The transformer compiled unchanged. The document was **already broken in production (HTTP 500)**: `MeetingController` declared the EF entity `Data.Meeting` instead of the DTO `Data.Api.Meeting`, and three endpoints had no HTTP method attribute, so they were missing. Fixed, with a test that generates the document.
- [x] Check that API consumers can handle OpenAPI 3.2, or pin `OpenApiVersion` to 3.1. Decided: OpenAPI 3.2.

---

### B.5 Public API as minimal APIs (step 2.1B)
The public API (`/api/...`, API key) has four read-only GET endpoints in `App/Api` controllers. The app's own browser calls (`/app/...`) are already minimal APIs (`App/Endpoints`).

**Why:**
- `TypedResults` (for example `Results<Ok<IEnumerable<Data.Api.Meeting>>, NotFound>`) tie the documented type to the returned one. The OpenAPI document was broken because `[ProducesResponseType]` pointed at the EF entity `Data.Meeting` while the service returned the DTO.
- The API key becomes a filter or policy on the `/api` route group, like the `User` policy on `/app`, instead of a middleware that checks paths.
- One style for all endpoints, and less to maintain (no controllers or MVC JSON options).

**Structure (no code duplication):**
- A class library `SourceCode/Api` with the endpoints, `MapPublicApi()` and the API key filter (the API key check and `UserService` lookup move there or to Services). It references `Data.Api` and `Services`, like the app does.
- The app calls `app.MapPublicApi()`. If the API ever needs its own App Service (independent deploys, availability, scaling), a small host project calls the same `MapPublicApi()` and the workflow gets one more deploy job. Duplication of entities or services only arises if the API leaves this solution, so it should stay here.
- A separate app is not worth it today (four endpoints, Free plan).

**To decide before the step:**
- [x] **JSON format.** The controllers use `ReferenceHandler.Preserve` and `WriteIndented`, so lists are returned as `{"$id":"1","$values":[...]}`. Minimal APIs use other JSON options, so a straight switch changes the format. Either configure the same options for the `/api` group (no change for consumers), or switch to plain arrays (cleaner; then announce it, preferably as `/api/v2/...`). **Decided 2026-11-14: keep the current format** (same options on the `/api` group). Plain arrays only as a future `/api/v2`.
- [x] **Who uses the API** today, to judge what a format change would break. **External users hold API keys**, so the format must stay or be versioned.
- [x] Whether an empty result should stay `404 Not Found` (today) or become `200` with an empty list (a behaviour change, so a separate step). **Decided: `200` with an empty list, as step 2.1C** after 2.1B, with a release note bullet since external consumers see it. 2.1B keeps `404`.

## C. Architecture: static SSR first, SignalR only where needed

**Goal:** make static server-side rendering the default. Pages render as plain HTTP request/response and forms post normally. Interactive Server (SignalR circuits) is kept only for the few components that really need live interaction.

**Why:**
- No circuit per user, so less server memory, fewer Azure SignalR connections and lower cost. If almost nothing stays interactive, the Azure SignalR Service may not be needed at all.
- No "reconnecting…" problems on poor mobile connections or after a deploy.
- Ordinary URLs: bookmarkable lists and filters, a back button that works, and pages that are easier to cache and index.
- Shared validation: the same DataAnnotations rules run in the browser (.NET 11) and on the server.

**Prerequisites:** the move to the Blazor Web App model (B.2) and .NET 11 (B.1).

### C.1 Inventory and classification
Current size: 78 page components, 61 component files with `@onclick`, `@onchange`, `@oninput` or `@bind`, 5 `EditForm`s (21 pages use the shared `EditTemplate`), 7 `QuickGrid`s, and 3 files using `IJSRuntime`.

- [x] Classify every page into one of these groups: *(replaced by the stage 3 steps; in the end every page became static SSR)*
  - **Read-only.** Lists, details, Markdown content. Switch to static SSR directly.
  - **Form.** Edit and create pages. Use static SSR with `EditForm` + `FormName` + `[SupplyParameterFromForm]` and POST → redirect → GET.
  - **Truly interactive.** Live updates, drag/drop, complex client state. Keep these as interactive islands (`@rendermode InteractiveServer` on the component, not the whole page).
- [x] Record the result in a table in this document so progress can be tracked. *(replaced: the stage 3 table)*

### C.2 Patterns to replace in SSR pages
| Interactive pattern today | SSR replacement |
|---|---|
| `@onclick` buttons that change state | A `<form method="post">` with a named submit button, or a link with query parameters |
| `@bind` + `@onchange` filters (list pages) | A GET form, with filter state in the query string (see A.5) |
| Delete via `OnDeleteCallback` | A POST form (with antiforgery) → redirect to the list, plus a confirmation step: a separate confirm page or `<dialog>` |
| Toasts via `IToastService` | TempData message after redirect (see A.1) |
| `Blazored.LocalStorage` | Query string, cookie or user setting (see A.5) |
| `BlazoredTypeahead` | `<datalist>` + JSON endpoint (see A.2) |
| QuickGrid in-memory paging and sorting | QuickGrid URL-based paging and sorting (.NET 11) |
| `IJSRuntime` calls (3 files) | A JS module loaded via `<script type="module">` or a JS initializer. `IJSRuntime` isn't available in static SSR. |
| `NavigationManager.NavigateTo` after save | `NavigateTo` during SSR form handling produces a redirect, so it still works, but check every case |

- [x] Rework the shared components so they work without interactivity: `EditTemplate`, `AppButton` (`OnClickCallback` → submit or link), `AppInput*`, `ListboxSelector`, `Paginator` and `TableTemplate`. With 142 `AppButton` and 113 `AppInputText` usages, these components give the biggest payoff. *(done in stage 3)*
- [x] Turn on enhanced navigation and enhanced form handling (`data-enhance`) so pages don't fully reload. This works without SignalR. *(done in stage 3)*

### C.3 Forms and shared validation (client + server)

**How it works in .NET 11 (as understood from the docs):**
- A static SSR `EditForm` with `<DataAnnotationsValidator />` renders its validation rules as metadata in the HTML. Blazor's JS validates fields in the browser when they lose focus, and again on every keystroke once there is an error. Invalid forms are blocked before submit.
- After the POST, the **same** attributes run on the server, and the server stays authoritative. So yes: the rules are written once on the model and used in both places.
- Built-in client-side support covers `Required`, `StringLength`, `MinLength`, `MaxLength`, `Range` (numeric only), `RegularExpression`, `EmailAddress`, `Url`, `Phone`, `Compare` and a few more.
- Custom attributes implement `IClientValidationRuleProvider` and get a matching JS validator registered with `Blazor.formValidation.addValidator(...)`. Without the JS part, they run on the server only.
- Cross-field and conditional rules (`IValidatableObject`, `When(...)`) and async rules (database lookups) run on the server only in static SSR.
- Localisation: with `AddLocalization()` + `AddValidation()` (`Microsoft.Extensions.Validation`), `ErrorMessage` and `[Display(Name=…)]` are used as resource keys and localised on the server. The client then shows the same localised texts.
- Nested objects and collections need `AddValidation()` and `[ValidatableType]`. Without them, only top-level properties are validated.
- **FluentValidation is not supported by this mechanism.** It can still validate on the server after the post, but its rules never reach the browser.

**What we have today (`App/Validators`, 23 validators):**
| FluentValidation rule | Count | DataAnnotations equivalent | Client-side |
|---|---|---|---|
| `WithName(localizer[…])` | 168 | `[Display(Name = "Key", ResourceType = …)]` or a built-in localisation key | – |
| `MaximumLength` / `MinimumLength` / `Length` | 124 | `[StringLength]`, `[MinLength]`, `[MaxLength]` | ✅ built in |
| `NotEmpty` / `NotNull` | 44 | `[Required]` | ✅ built in |
| `InclusiveBetween` / `GreaterThan*` | 29 | `[Range]` | ✅ built in (numeric) |
| `EmailAddress` | 1 | `[EmailAddress]` | ✅ built in |
| `MustBeOrdinaryText` (+ `OrNull`) | 59 | custom `[OrdinaryText]` + JS validator | 🔧 custom |
| `MustBeSelected` | 33 | `[Range(1, int.MaxValue)]` or custom `[Selected]` | ✅ / 🔧 |
| `MustBeValidYear` | 18 | custom `[ValidYear]` (the upper bound depends on the current year) | 🔧 custom |
| `MustBeCapitalizedCorrectly` | 17 | custom `[Capitalized]` + JS validator | 🔧 custom |
| `IsEmptyOrInclusiveBetween`, `MustBeDccAddressOrEmpty`, `MustBeColor`, `MustBeMacAddress`, `MustBeLocoAdresses`, `MustBeValidEmailAdresses` | ~15 | custom attributes, some possibly as `[RegularExpression]` | 🔧 custom, or server only |
| `When(...)` conditional, `IsRegionRequired` | ~12 | `IValidatableObject` | ❌ server only |

**Decision (2026-11-11): ✅ DataAnnotations, on separate form models in `App`.** FluentValidation will be phased out, so option A.3 A (our own `FluentValidationValidator`) isn't needed. Each form gets its own model with DataAnnotations. The EF entities in `Data` stay free of validation attributes, and mapping between the two is done with extension methods (see C.4).

Consequences:
- About 7 custom attributes need both a C# and a JS implementation, and the two must behave identically (empty values, case, Unicode, including `IsText()`). Unit-test the C# side and put the JS validators in one file.
- The validation messages in `Validators.*.resx` / `App.*.resx` are reused as resource keys. Their `{PropertyName}` placeholders become `{0}`.
- The public API (`SourceCode/Api`) uses its own DTOs from `Data.Api` and isn't affected.

**Tasks:**
- [x] Do a pilot with a simple form (`Region` or `Operator`): form model, mapping extensions, attributes, localisation, SSR form handling and tests. Check it in all five languages. Then adjust this document with what was learned.
- [x] Write the custom attributes (`OrdinaryText`, `Capitalized`, `ValidYear`, `DccAddress`, `Color`, `MacAddress`, …) with `IClientValidationRuleProvider` and the matching JS validators in a JS initializer (`ModulesRegistry.lib.module.js`). *(done in steps 3.5 and 3.6, with changes: capitals and colours are corrected rather than validated, and the validators are in `wwwroot/js/form-validation.js`)*
- [x] Convert the remaining validators one by one into form models. Delete each FluentValidation class once its form is converted.
- [x] When all are converted, remove the `FluentValidation` package, `App/Validators` and `ValidatorsExtensions.cs` (2026-11-21).

### C.4 Form models and mapping to/from entities

**Why separate form models (beyond validation):**
- **Protection against overposting.** In static SSR, `[SupplyParameterFromForm]` binds whatever fields are posted. If an EF entity is bound directly, a crafted POST could set `OwnerId`, `IsDeleted`, foreign keys or other properties that aren't on the form. A form model contains only the fields the form is meant to edit, so it also works as an allow-list.
- **Form-friendly types.** For example, `string` for an input that is parsed later, `int?` for "nothing selected" instead of `0`, flat properties for nested entities, and composite values (`FromParts`) split into separate fields.
- **Decoupling.** Renaming a database column doesn't affect form markup, and vice versa.

**Conventions (proposal):**
- Location: `App/Forms/<Aggregate>/`, for example `App/Forms/Regions/RegionFormData.cs` and `App/Forms/Regions/RegionFormExtensions.cs`. The namespace follows the folder (`.editorconfig` enforces this).
- Name: `<Entity>FormData`. Use a plain `class` with `{ get; set; }`, since model binding needs settable properties and a parameterless constructor.
- Keys (`Id`, parent ids) are kept as hidden fields **but** never trusted for authorisation. The service checks ownership and permissions using the loaded entity, as it does today.
- One `static class <Entity>FormExtensions` per form, written with the **C# 14 / .NET 10 extension syntax** (`extension(...)` blocks, not `this` parameters). It has at least two extension blocks:
  - one extending the **entity** with `AsFormData()` (entity → form data);
  - one extending the **form data** with `AsEntity(...)` (form data → entity).

  More blocks can be added when needed, for example one extending `IEnumerable<Region>` for lists.

```csharp
namespace ModulesRegistry.Forms.Regions;

public static class RegionFormExtensions
{
    extension(Region entity)
    {
        // Entity → form data (GET: populate the form)
        public RegionFormData AsFormData() => new()
        {
            Id = entity.Id,
            LocalName = entity.LocalName,
            EnglishName = entity.EnglishName,
            CountryId = entity.CountryId,
            // ...
        };
    }

    extension(RegionFormData form)
    {
        // Form data → entity.
        // POST edit:   form.AsEntity(existing) only touches the fields the form owns.
        // POST create: form.AsEntity() starts from a new entity.
        public Region AsEntity(Region? existing = null)
        {
            var entity = existing ?? new Region();
            entity.LocalName = form.LocalName.Trim();
            entity.EnglishName = form.EnglishName.NullIfEmpty();
            entity.CountryId = form.CountryId!.Value;
            // ...
            return entity;
        }
    }
}
```

The same extension syntax should be used for all **new** extension methods in the solution. Existing `this`-style extension classes can be converted when they're touched anyway; both styles are source- and binary-compatible for callers.

**Important: the services' save pattern.** Today `SaveAsync` does `dbContext.Entry(existing).CurrentValues.SetValues(entity)`, which copies **every** scalar property from the incoming entity. If a page builds a new entity from the form with only the form's fields set, `SetValues` overwrites every field not on the form with default values (`null`, `0`, `false`). This would cause data loss.

So the page has to work like this when saving an edit:
1. Load the current entity (via the service's `GetAsync`/`FindAsync`).
2. `form.AsEntity(entity)`: only the form's fields change. Never call `form.AsEntity()` without the existing entity when editing.
3. Call `SaveAsync(principal, entity)` as today. `SetValues` then copies an otherwise unchanged entity, which is safe.

Alternative (a larger change): let the services take a delegate, `SaveAsync(principal, id, Action<Region> apply)`, and run `apply` on the entity loaded in their own `DbContext`. That avoids loading the entity twice, but it touches every service. Start with the pattern above and consider this later.

- [x] Go through every `SaveAsync` in `Services/Implementations` and note the entities that have properties the form doesn't own (owner, audit fields, timestamps, computed values). These are the most important cases to test. *(replaced: each form's tests check that an edit keeps what the form doesn't own)*

**Collections and child entities:** most child entities (station tracks, exits, customers, cargo) are already edited on their own pages and become their own form models. Only add a list of sub-form models where a form edits a collection at the same time. Mapping a list back to entities (adding, updating and removing children) is the hardest part, and is done explicitly in `AsEntity`.

**Select lists and lookup data** (countries, standards, owners) are **not** part of the form model. The page loads them separately on each request, including when re-rendering after a failed validation.

**Why hand-written extension methods and not a library:**
- They're explicit, searchable and easy to debug, with no reflection or configuration.
- They're fully under our control: trimming, `NullIfEmpty`, parsing and unit conversions are written exactly where they belong.
- No dependency. AutoMapper now has commercial licence terms. Mapperly (a source generator) is an option if the hand-written code grows too large, but with about 23 forms that's unlikely.
- The downside is that a new property can be forgotten in the mapping. Round-trip tests (below) catch that.

**Testing:**
- [x] Create `TestCode/App.Tests` (MSTest v4, like the other test projects).
- [x] For each form, write tests that: *(`App.Tests/Forms`)*
  - check that `entity.AsFormData().AsEntity(copy)` changes no property;
  - check that `AsEntity(existing)` leaves properties outside the form unchanged;
  - run the validation (`Validator.TryValidateObject(form, …, validateAllProperties: true)`) with valid and invalid values;
  - run the C# side of each custom attribute against a shared table of test values, and keep that table in sync with the JS validator.
- [ ] Optional, not done: a reflection-based test that fails if an entity gets a new public property that is neither mapped nor explicitly excluded. This is a safety net against forgotten mappings.

### C.5 Remaining interactive islands
*Done in step 3.7 (1.16.0): nothing stayed interactive, and the Azure SignalR Service and SignalR are gone.*
- [x] Identify components that must stay interactive and give them `@rendermode InteractiveServer` individually. *(none)*
- [x] Turn on `AutoPause` (B.3) for these, so idle tabs don't hold circuits open. *(not needed)*
- [x] Evaluate whether the remaining load justifies the **Azure SignalR Service** (about $50 per month, by far the largest cost; the database is about $5), or whether the app's own SignalR is enough. **Goal (2026-11-15): remove it** once SSR is done; today the app's own SignalR is too limited (`AddAzureSignalR`, `ServerStickyMode.Required` in `Program.cs`). Removing it would also remove the deprecated `Microsoft.Azure.SignalR` package (A.4).
- [x] Consider `CacheView` for expensive static parts. *(used for Release notes, step 3.2)*

### C.6 Security and authentication in SSR
- [x] Antiforgery: in .NET 11 every SSR form post is validated automatically. Check that every `<form method="post">` gets the token (via `EditForm` or `<AntiforgeryToken />`). *(checked 2026-11-24: every plain POST form has `<AntiforgeryToken />`)*
- [x] Authorisation: `[Authorize]` on pages, `AuthorizeView` and `AuthorizeRouteView` work in SSR. Check that `ApplicationClaimsTransformation` runs on every request, which happens naturally with SSR. *(static SSR since 1.16.0)*
- [ ] Security headers: SSR with fewer inline scripts and styles makes a stricter CSP possible. Revisit the policies currently left out of `App/Security`.
- [ ] **Server-side sessions** (noted 2026-11-18, to do after 3.3): the cookie holds only the user's `ObjectId` and email, and the claims are read from the database on every request, but a cookie can't be revoked: sign-out only deletes it in that browser, and a copied cookie is valid for the default 14 days, renewed on use (`IsPersistent`, no `ExpireTimeSpan`). `ObjectId` is also the token in the confirm/reset-password mail and the user's API key. Plan: a `UserSession` table (id of 32 random bytes, only its hash stored; user id, created, last used, expires); sign-in creates a row and the cookie gets only the session id as a claim; `ApplicationClaimsTransformation` starts from the session joined to the user (still one query); sign-out deletes the row, setting a password deletes all the user's rows, expired rows are deleted at sign-in; an explicit `ExpireTimeSpan`; no email claim (the test mail in user administration reads the address from the database). Two releases: the table, then the switch (every user signs in once more). `ITicketStore` (`CookieAuthenticationOptions.SessionStore`) is the built-in alternative, but stores the whole ticket, which isn't needed when the claims are rebuilt anyway.

### C.7 Suggested order
*Followed in stage 3, done.*
1. Shared components (`AppButton`, `AppInput*`, `EditTemplate`) are made to work in both modes.
2. Read-only pages and Markdown/content pages.
3. List pages (filters → query string, QuickGrid URL state, LocalStorage removed).
4. Forms: create App.Tests, run the validation pilot (form model + mapping + attributes), then one aggregate at a time.
5. Remaining interactive islands, then decide on the Azure SignalR Service.

---

## D. Database definition: SQL project (DACPAC) vs EF Core migrations

**Question:** should the schema move from `Database.sqlproj` (DACPAC) to EF Core migrations, partly to keep open the option of PostgreSQL, where DACPAC doesn't work?

### D.1 Current state (surveyed 2026-11-11)
| What | Count | Comment |
|---|---|---|
| Tables (`dbo/Tables`) | 62 | `IDENTITY`, `DATETIMEOFFSET` (20), `NVARCHAR(MAX)`, `SEQUENCE` (4), `SYSDATETIMEOFFSET()` defaults |
| Views (`dbo/Views`) | 21 | 3 are mapped in EF as keyless (`ToView`) and the rest are used through raw SQL |
| Stored procedures | 16 | Waybill generation and lists, module and admin queries. Up to about 135 lines of T-SQL each. |
| Triggers | 16 | All `INSTEAD OF DELETE` cascades. They exist because SQL Server forbids multiple cascade paths. |
| Seed data (`dbo/Scripts/Initial data`) | 10 tables | Country, Scale, NHM, OperatingDay and others |
| Direct ADO.NET with `SqlConnection`/`SqlCommand` | about 12 places in 6 services | `WaybillService`, `LayoutService`, `EmptyWagonOrderService`, `ModuleService`, `ModuleOwnershipService`, `StationCustomerWaybillsService` |
| Raw SQL via EF (`FromSqlRaw`, `ExecuteSqlInterpolated`) | 4 | Includes `EXEC [proc]` with T-SQL syntax |
| EF model completeness | incomplete | `HasMaxLength`/`HasIndex` only in about 17 entity files, and delete behaviours only partly configured. The SQL files are the real schema definition today. |

The SQL project is the old (non-SDK) format. That's why `dotnet build` can't build it and the solution can't be restored with `dotnet`.

### D.2 Evaluation

**Moving to EF migrations doesn't by itself make PostgreSQL possible.** Migrations are tied to the database provider: the generated code and the model snapshot contain provider-specific SQL types and annotations. The real obstacles to PostgreSQL are in the **SQL code and the C# code**, not in how the schema is maintained:
- 16 stored procedures and 21 views in T-SQL (`ISNULL`, `STRING_AGG`, `[brackets]`, `TOP`, temporary tables and so on) must be rewritten in PL/pgSQL, or better, as LINQ.
- 16 triggers must be replaced. PostgreSQL allows multiple cascade paths, so most can become plain `ON DELETE CASCADE`. Alternatively, the deletes can be done explicitly in the services, which works on both databases.
- About 12 places use `SqlConnection`/`SqlCommand` directly. These must go through EF (`FromSql`, `SqlQuery<T>`, LINQ) or `DbConnection`/`DbCommand` with portable SQL.
- **`DateTimeOffset`:** PostgreSQL's `timestamptz` doesn't store the offset, only the UTC instant. Npgsql only accepts offset 0. Every `DATETIMEOFFSET` column (20) must be checked to see whether the offset matters.
- **Case sensitivity:** PostgreSQL compares strings case-sensitively by default, while our SQL Server collation is case-insensitive. Searches on names and emails, uniqueness checks and sorting with Swedish, Danish and Norwegian å/ä/ö/æ/ø need `citext` or ICU collations (nondeterministic, to get case-insensitive comparison).
- PascalCase identifiers have to be quoted in PostgreSQL. The common solution is a snake_case naming convention (`EFCore.NamingConventions`).

**But EF migrations have value on their own, even if we stay on SQL Server:**
- ✅ **No manual duplicate maintenance.** Today the C# property, the EF mapping and the SQL file must be kept in sync by hand. With migrations, the C# model is the single source of truth.
- ✅ **The schema change and the code ship in the same release.** The current three-step procedure (change → publish the DB, which breaks the app → publish the app) can be replaced by a migration step in the release pipeline that runs just before the app deploy.
- ✅ Reproducible databases for development and tests from `dotnet ef database update`, or Testcontainers in integration tests.
- ✅ The whole solution can be built with `dotnet` (no `.sqlproj`).
- ⚠️ **Renames are dangerous.** EF can interpret a column rename as drop + add, which loses data. Every migration must be reviewed by hand (`RenameColumn`). DACPAC's `refactorlog` handles this better today.
- ⚠️ We lose declarative schema comparison and VS design-time validation of the SQL code. Views and procedures become plain `migrationBuilder.Sql(...)` strings with no compile-time checking, which is a further reason to replace them with LINQ.
- ⚠️ DACPAC is "desired state" (compare and publish), while migrations are "ordered steps". Changes made by hand in SSMS without a migration cause drift that's harder to spot.

**Alternative if we stay on SQL Server for good:** convert the SQL project to the SDK-style format `Microsoft.Build.Sql`. Then it builds with `dotnet build` and in CI, and we keep DACPAC's strengths. This doesn't remove the duplicate maintenance and doesn't help with PostgreSQL.

### D.3 Recommendation

> **Under review (2026-11-23):** this recommendation stands until a thorough comparison of EF Core migrations, the SQL project (DACPAC, also as SDK-style `Microsoft.Build.Sql`) and other viable alternatives has been made, after stage 5. Phase A (stage 5) and the model completion in phase B (step 4.1) go ahead either way.

**Move to EF Core migrations, in phases, and treat PostgreSQL as an option, not a goal.** The main reason is to get rid of the duplicate maintenance and the risky deploy order. PostgreSQL becomes *possible* once the SQL Server dependencies in the code are gone (phase A), and that work pays off whether or not we ever switch.

**Phase A: reduce SQL Server coupling (useful no matter what)** *(stage 5, in progress)*
- [ ] Replace all `SqlConnection`/`SqlCommand` usage with EF Core: LINQ where possible, otherwise `Database.SqlQuery<T>()` or `FromSql` with parameters. This also removes `Microsoft.Data.SqlClient` as a direct dependency of `Services`.
- [ ] Go through the 16 procedures: rewrite as LINQ or C# where reasonable. **The waybill chain is the first and largest case (see D.5).**
- [ ] Go through the 21 views: map the needed ones as keyless entities (`ToView`) or replace them with LINQ projections.
- [ ] Replace the 16 cascade triggers with explicit deletes in the services (in a transaction), or with `DeleteBehavior.Cascade` where SQL Server allows it. Write tests that delete a parent and check the children.

**Phase B: complete EF model + baseline migration (still SQL Server)** *(the model is done in step 4.1; the rest is set aside with 4.2 and 4.3)*
- [x] Complete the EF model so it fully describes the schema: column types (`HasColumnType` for `smalldatetime`, `datetimeoffset(7)`), `HasMaxLength`, nullability, defaults (`HasDefaultValueSql`), indexes, unique constraints, delete behaviours, sequences and check constraints.
- [ ] Create the baseline: `dotnet ef migrations add Baseline` in a separate migrations assembly (for example `SourceCode/Data.Migrations.SqlServer`), so a PostgreSQL set can live alongside later.
- [ ] **Verify the baseline:** create an empty database from the migration and compare it with production using schema compare. The existing `.scmp` files can be reused. Iterate until the only differences are deliberate.
- [ ] Add views, remaining procedures and seed data to the baseline with `migrationBuilder.Sql(...)`, or seed data with `HasData` for small static tables.
- [ ] Mark the baseline as already applied in production (a row in `__EFMigrationsHistory`) so it isn't run against the existing database.
- [ ] Deploy: produce an **idempotent script** (`dotnet ef migrations script --idempotent`) or a **migration bundle** (`dotnet ef migrations bundle`) in the release pipeline, and run it before the app deploy. **Don't** use `Database.Migrate()` at app startup in production: it causes race conditions with several instances and requires DDL permissions for the app identity.
- [ ] Write a migration routine for developers: always review the generated migration, handle renames explicitly, keep each migration small, and never edit a migration that has already been deployed.
- [ ] Retire `Database.sqlproj` and its `.scmp` files. Update `CLAUDE.md`, `System Design Documents/Overview.md` and the solution file.

**Phase C: PostgreSQL (only if we decide to switch)** *(set aside, stage 6)*
- [ ] Create a separate migration set for Npgsql (`Data.Migrations.Postgres`) with a **fresh** baseline generated from the model. Don't translate the SQL Server migrations.
- [ ] Choose the provider at startup via configuration (`UseSqlServer` / `UseNpgsql`). `_ModulesDbContext.cs` and `Program.cs` currently hard-code `UseSqlServer`.
- [ ] `DateTimeOffset`: based on the analysis in D.4, if the offset means "local time at a location", store the UTC instant in `timestamptz` and the time zone (IANA id, for example `Europe/Stockholm`) on the owning entity (meeting or layout). Don't depend on the offset stored in the value.
- [ ] Decide the collation (`citext` or ICU) and the naming convention (snake_case).
- [ ] Rewrite the remaining SQL (procedures and views from phase A) for PostgreSQL.
- [ ] Data migration: a one-off ETL (for example pgloader or our own tool) with row-count and checksum verification. Rehearse it on a copy, then decide on a maintenance window.
- [ ] Run the integration tests against both databases (Testcontainers) during the transition.
- [ ] Azure: Azure Database for PostgreSQL Flexible Server. Compare cost and backup/restore with the current Azure SQL setup.

### D.4 Open questions
- ✅ **Is the database shared with other applications?** **Answer (2026-11-11): no, not currently.** This app is the only owner of the schema and the migrations. If timetable data is added to the database in the future, it gets new tables through the same migrations (possibly in its own schema, `timetable`).
- ⚠️ **Is the offset in the `DATETIMEOFFSET` columns used for anything?** **Answer: unknown, possibly time-zone related.** Becomes a task (step 5.9):
  - [ ] For each of the 20 `DATETIMEOFFSET` columns, analyse the actual values in production: `SELECT DATEPART(TZOFFSET, <col>) AS Offset, COUNT(*) FROM <table> GROUP BY DATEPART(TZOFFSET, <col>)`.
  - [ ] Find where the offset is read or shown in code (`.Offset`, `.LocalDateTime`, `ToLocalTime()`, formatting).
  - [ ] Conclusion per column: "UTC instant only" or "local time at a location". The latter needs a time-zone design before any PostgreSQL move (see phase C).
- [x] Order relative to chapter C: phases A and B can run in parallel with the SSR work, but avoid changing forms and the database schema for the same aggregate at the same time. *(chapter C is done)*

### D.5 Example: waybill generation, from layered views to code

The waybills are the first and largest case in phase A. The logic is spread over four layers of SQL today.

**Today:**
```
Level 1  Base cargo views, one per customer type
         ModuleCustomerCargo · ExternalCustomerCargo · ShadowYardCustomerCargo
         (+ LayoutCustomerCargo, GroupCustomerCargo for layout and group waybills)
            │
Level 2  Unions
         SupplierCustomerCargo · ConsumerCustomerCargo
            │
Level 3  Six waybill views (about 85 lines each, must have IDENTICAL column order)
         {Module, External, ShadowYard} × {Supplier, Consumer}Waybill
            │
Level 4  Procedures
         GetStationCustomerWaybills (UNION of the six views)
         GetLayoutWaybills2 (+ GetSimilarLayoutsAtMeeting, ModuleOwnerNames)
         GetGroupWaybills
         AddGenerated{Module,External,ShadowYard}Waybills
         GetEmptyWagonOrders
            │
Code     WaybillService · StationCustomerWaybillsService · EmptyWagonOrderService
         via SqlConnection + SqlCommand + reader.MapWaybill(...)
```

**Problems:**
- The business rules (which supplier matches which consumer: cargo, direction, operating days, valid years, empty return or same cargo return) are hidden in JOIN and WHERE clauses spread across many views.
- The six waybill views must be kept identical in column order by hand, since `UNION` depends on position.
- No unit tests. The only test (`WaybillExtensionsTests`) covers formatting, not generation.
- Everything is T-SQL and ADO.NET, so it is the biggest single obstacle to EF migrations and PostgreSQL.

**Target design:**
- **Level 1 → LINQ projections.** Each customer type's cargo rows are loaded into **one** common C# record (for example `CustomerCargo`). Filter early (by station, layout or group) and use `AsNoTracking`.
- **Levels 2–3 → a pure C# function.** A `WaybillGenerator` in `Services` takes lists of suppliers and consumers and returns `Waybill` objects (`Services/Models/Waybill.cs` already exists). It has no database dependency, so it can be fully unit-tested.
- **Level 4 → service methods** that compose load + match + filter. `AddGenerated*` becomes: generate in C#, compare with existing waybills, insert the new ones via EF in a transaction.
- `ModuleOwnerNames` and `GetSimilarLayoutsAtMeeting` → LINQ.
- `reader.MapWaybill(...)` and the `SqlCommand` code in these services are removed.

**Method (behaviour must not change):**
1. **Document the matching rules** from the views in `System Design Documents/Waybills.md` before writing any code. This is also useful knowledge in its own right.
2. **Characterisation tests ("golden master").** Run the current procedures against a copy of production for a representative set of stations, layouts and groups. Save the results as JSON in the test project. The new implementation must produce the same rows. Every difference must be explained (a bug in the old version or in the new one) and documented.
3. **Unit tests for `WaybillGenerator`** with small hand-made cases: year ranges, operating days, empty return, same cargo return, shadow yards and external stations.
4. **Switch one consumer per release.** The old view or procedure stays in the database for one more release, so the app can be rolled back by redeploying the previous version.
5. **Drop the views and procedures in the following release,** once the new code has run in production without problems.

**Performance:** data volumes are small (hundreds of rows per station or layout). Measure response times before and after on the largest layout.

**Gains:** testable and documented business rules, about 20 fewer SQL objects to carry into EF migrations or port to PostgreSQL, and no `SqlCommand` in the waybill services.

**Unused database objects** (referenced by neither code nor other SQL objects; first check whether they're run by hand in SSMS):
`GetLayoutWaybills` (replaced by `GetLayoutWaybills2`), `GetRegisteredModules`, `GetMeetingAdministrators`, `GetLayoutParticipantEmail`, `ChangeAdministratorPrivilege`, `NullifyRedundantStationCustomerTrackOrArea`, `RemoveUnreferencedDocuments`, `StationScale`, `LayoutParticipantsAvailableModule`.
- [ ] Check them and remove the unused ones (or move admin scripts to `dbo/Scripts`, outside the schema). *(step 5.8)*

---

## E. Verification

*Replaced by the definition of done in the roadmap rules, which every step follows.*
- [x] `dotnet build`, plus both test projects green.
- [x] Manual browser check: notifications, person search, validation messages on all four forms, list filters kept between visits, and QuickGrid paging and sorting.
- [x] Check every fully supported language (en, de, da, sv, nb).
- [x] Add a `RELEASENOTES.md` section with the date for each release, with bullets for the changes that affect the users or the app's security.


---

## F. Automated build and deployment

### F.1 CI: build and test on every push
- Runner: `ubuntu-latest` with `actions/setup-dotnet` (SDK 10.0.x; `global.json` has no version pin). Framework-dependent output runs on the App Service no matter which OS built it.
- Build and test the projects one by one. The `.slnx` includes `Database.sqlproj`, which `dotnet` can't restore.
- No secrets are needed: the tests that need the database (`VehicleImporterTests`) are already marked `[Ignore]`.
- `ContentServiceTests.ReadsMaxDate` compares with the file's last write time on disk. After a git checkout, that's the checkout time, so the test must be rewritten (for example, set the file time in the test, or test with a temporary file).

### F.2 Deploy when the version is stepped up
**Trigger:** push to `master`. The job reads `<Version>` from `Directory.Build.props` and compares it with the git tags. It deploys only if the tag `v<Version>` doesn't exist. This makes the run idempotent: re-running it, or pushing documentation changes, never deploys twice. It can also be started by hand (*Actions → Build and deploy → Run workflow*); the option *force* redeploys the current version even though it's already tagged.

**Steps in the job:**
1. Read the version; stop (successfully) if the tag `v<Version>` already exists.
2. Read the `## Release <Version>` section in `RELEASENOTES.md`. Every release has one with its date and at least one bullet (`- Maintenance update.` when no change affects users or security) (definition of done, item 3).
3. Build and run all tests.
4. `dotnet publish SourceCode/App/App.csproj -c Release -o publish`, then check that the published `TermsOfUse.md` starts with its `LastModified` line.
5. `azure/login` with OIDC (no stored password), then `azure/webapps-deploy` to `ModuleRegistry`.
6. Create the tag `v<Version>` and a GitHub release, with the section's bullets as its body.

The job runs in a GitHub environment called `production`. Then Azure only trusts this environment, and approval rules can be added if wanted.

**Content dates:** a fresh checkout gives every file the checkout time as its timestamp. Markdown content whose modification time matters must have an explicit `<!-- LastModified: ... -->` first line (step 1B.2). Today this is only `TermsOfUse.md`, whose date decides whether users must accept the terms again. Update the line only when the terms really change.

**Rollback:** the `production` environment only accepts `master`, so a rollback is a `git revert` of the faulty commit plus a new version number, pushed to `master`. Publishing from Visual Studio no longer works (step 1B.4).

### F.3 Setup outside the repository (done once)
**In Azure:**
- [x] User-assigned managed identity `id-moduleregistry-deploy` in resource group `Tellurian.Trains` (search the top bar for "Managed Identities").
- [x] Federated credential `github-production`, issuer `https://token.actions.githubusercontent.com`, subject `repo:tellurianinteractive/Tellurian.Trains.ModulesRegistryApp:environment:production`. Note: the Portal suggests the immutable format with IDs (`tellurianinteractive@57481455/...@332267854`), but the repository uses GitHub's default subject format (`use_immutable_subject: false`), so the default format must be used.
- [x] Role **Website Contributor** for the identity on the `ModuleRegistry` web app only.
- [x] Remove the obsolete app setting `WEBSITE_NODE_DEFAULT_VERSION` (was `6.9.1`). With it, Kudu's deployment script crashed (`util.promisify is not a function`) and copied nothing, yet reported "Deployment successful". Visual Studio's Web Deploy doesn't use Kudu's script, so it never showed. The workflow now verifies that the deployed `ModulesRegistry.dll` matches the build output.
- [x] Basic authentication for SCM and FTP turned off, FTP disabled (step 1B.4). Kudu still accepts Entra ID tokens, which the workflow uses.
- [x] Minimum TLS version 1.2 for the deployment endpoint (`scmMinTlsVersion`, was 1.0). The site itself already required 1.2.
- Note: the plan is **F1 (Free)**: no *Always On*, so the site sleeps when idle and starts slowly after a deploy or restart.

**In GitHub** (repository Settings):
- [x] *Environments* → `production`, deployment branches restricted to `master`. Optionally a *Required reviewer* for manual approval before each deploy.
- [x] Environment secrets `AZURE_CLIENT_ID` (the identity's Client ID, not the Object ID), `AZURE_TENANT_ID` (same as the Directory ID) and `AZURE_SUBSCRIPTION_ID`.
- [x] *Actions → General*: Actions allowed (check the organisation settings too). The workflow requests `contents: write` (tags and releases) and `id-token: write` (OIDC) itself.
- [x] Ruleset *Protect master history*: no force pushes or deletion of `master`. Normal pushes are unaffected.
- [x] Ruleset *Protect release tags*: tags `v*` can't be deleted or moved (the deploy workflow decides by them); creating new ones still works.
- [ ] Not now: requiring pull requests and a passing `build` job before merging. Add it (with admin bypass) if more people contribute code regularly.
- [x] Tag `v1.13.4` on the deployed commit `0aad653`.

---

## G. Localisation: one resource assembly and Tellurian.Localization

### G.1 Current state (2026-11-12)
- **Resource files in three projects**, each with its own set of translations:
  - `App/Resources/App.*.resx`: UI texts.
  - `Data/Resources/Strings.*.resx` and `Validators.*.resx`: entity names and validation messages.
  - `Services/Resources/Strings.*.resx`: service messages.
- **The same key can exist in several places**, with different texts or translations. For example, `NotFound` existed only in the Services resources while the UI used it through `App.resx`, so the key was shown to users (fixed in 1.13.9).
- **Own localisation code**: `Services/ILanguageService` + `LanguageService`, `Services/Extensions/LanguageExtensions` (fully supported languages, culture selection), `CultureInfoExtensions.GetMarkdownAsync` + `ContentService` (Markdown content per language, with the explicit `LastModified` line), and extensions in `Data/Extensions` that pick a language column on table rows (cargo and NHM names).
- **Tests since 1.13.9**: every text in a master resx file exists in sv, de, da and nb; every literal `Localizer["Key"]` in the App project exists in `App.resx`.

### G.2 Goal
- **One resource assembly** (for example `SourceCode/Resources`) with one set of `.resx` files per language, used by all projects. No duplicate keys, one place to translate.
- **Tellurian.Localization** (NuGet, currently 1.5.0, `net10.0`) instead of the app's own code: RESX, Markdown and object (language column) resource providers, `ILanguageService`, and a fallback chain from specific culture to language to default language to key.
- **Translators** keep working the same way (ResX Manager, `.xx.md` files); `CONTRIBUTING.md` is updated with the new location.

### G.3 Inventory (step 2B.1, 2026-11-14)

**Resource files** (master, keys, translations):

| Set | Keys | sv, de, da, nb | hu | pl | Accessed through |
|---|---|---|---|---|---|
| `App/Resources/App` | 572 | complete | 2 | 2 | `IStringLocalizer<App>` (154 injections) |
| `Data/Resources/Strings` | 80 | complete | 1 | 1 | generated class `Resources.Strings.X` and `ResourceManager` (enum names in `EnumExtensions`) |
| `Data/Resources/Validators` | 13 | complete | – | – | generated class `Resources.Validators.X` (15 uses) |
| `Services/Resources/Strings` | 218 | complete | 59 | 60 | generated class `Strings.X` (about 60 uses), `LanguageExtensions.GetLocalizedString` |

815 distinct keys in 883 entries. **62 keys exist in more than one file**: 27 in App and Services, 13 in App and Validators (all of Validators), 11 in Data and Services, 6 in all three, 5 in App and Data.

**11 conflicts, same key with different English text:**

| Key | Texts | Proposal |
|---|---|---|
| `AllWordsMustBeginWithCapitalLetter` | "…with **a** capital letter" (App) / "…with capital letter" (Validators) | App text |
| `MustBeValidDccAdresses` | "must be valid DCC addresses" (App) / "must be a valid DCC-adresses" (Validators) | App text |
| `NothingToDelete`, `RegistrationClosed` | only a full stop differs | one text, without full stop |
| `TicketIsValidTo` | `{0}` (Data) / `{0:d}` (Services) | `{0:d}` if all callers pass a date |
| `AppName` | "The Modules Registry" (App) / "The Module Registry" (Services) | "The Module Registry" (decided) |
| `From`, `To` | "From"/"To" (App labels) / "from"/"to" (Services, inside sentences) | two keys, decided by usage |
| `PasswordPolicy` | "Password policy" (App, a heading) / "Minimum length {0} characters, …" (Services, the rule text) | `PasswordPolicy` + `PasswordPolicyRules` |
| `Success` | "Success" (App) / "OK" (Services) | two keys, decided by usage |
| `Users` | "Users" (App) / "All users" (Data, Services) | `Users` + `AllUsers` |

**23 translation conflicts, same English text but different translations.** Some are plain mistakes from copying between languages: Norwegian "Samfunnsgruppe" in the German file, Danish "Fejl", "Oprett" and "Dage" in the Norwegian file, Norwegian "Dager" in the Danish file. Others depend on context: `Canceled` is "Avbokad" (a booking) or "Inställd" (a meeting), `Cargo` is "Gods" or "Last", and gender agreement differs (`Approved` "Godkänt"/"Godkänd", `Unknown` "Okänd"/"Okänt", `Straight` "Rakt"/"Raka"). These get a key per meaning where the usage differs, otherwise the correct translation.

**The app's own localisation code compared with Tellurian.Localization 1.5.0** (`net10.0`, works on `net11.0`):

| App today | Package | Gap |
|---|---|---|
| `ILanguageService.GetSupportedLanguages()` → `string[]` (also the public API `/api/languages/all/supported`) | `ILanguageService` → `IList<Language>` | Same name: replace it; the API keeps returning the two-letter codes of the fully supported languages. |
| `LanguageExtensions.LanguageCultureMap`: 12 languages in three tiers (UI: en, de, da, sv, nb; cargo names also nl, pl, it, fr; flag only: cs, sk, hu) | `Language(TwoLetterCode, IsFullySupported, CultureCode, CapitalizesNouns)` | The cargo tier isn't modelled: keep it as a list in the app, or add a property to `Language`. |
| `GetMarkdownAsync` + `ContentService`: `{name}.{lang}.md`, then `{name}.md` | `MarkdownResourceProvider`, same lookup | **The package takes `LastModified` from the file timestamp only.** The app reads the `<!-- LastModified: ... -->` line first, and removes it before rendering; the Terms of Use date depends on it. Extend the package first (1.6.0, via the local NuGet feed). |
| `ContentService.GetLastModifiedTimeOfTextContent` (latest of all language versions) | – | Keep in the app, or add to the package. |
| `ContentService.GetRemoteTextContent(href)` | `HttpMarkdownResourceProvider` | Check that it behaves the same in 2B.4. |
| `LocalizedName()`: reflection on a property named like the upper-case language code | `ObjectResourceProvider`: property matching the two-letter code, case-insensitively | Compatible. |

### G.4 Decisions for step 2B.2
- [x] **`hu` and `pl` stay partial**: they are there for printing waybills. Full support can come later. (Decided 2026-11-14.)
- [x] Resource project (decided 2026-11-14): `SourceCode/Resources` (assembly `ModulesRegistry.Resources`), referenced by Data, Services and App, with **one** set `Strings.resx` + `Strings.<lang>.resx`. The generated class `ModulesRegistry.Resources.Strings` keeps most static uses (`Strings.X`) unchanged apart from the namespace; `IStringLocalizer<App>` becomes `IStringLocalizer<Strings>`.
- [x] Key prefixes (decided): **none**. The duplicates almost always mean the same thing, and the 11 conflicts are resolved one by one as above.
- [x] `AppName` (decided): **"The Module Registry"** (also the browser tab title from now on).
- [x] Merged in 2B.2 (2026-11-14): 823 keys in `SourceCode/Resources/Strings*.resx`, the class generated by MSBuild. Keys used in two contexts got a second key (`UsersMenu`, `ParticipantCanceled`, `PasswordPolicyRules`, `TicketFrom`/`TicketTo`, `WaybillCargo`/`WaybillQuantity`, `NotApplicableOption`); translations copied from another language corrected (`Days` da/nb, `Community` de, `Fault` and `CreatePassword` nb). Checked in the browser in all languages, locally against production (read-only).
- [x] The app's `ILanguageService` is replaced, not kept beside the package's (2B.3, first part, 2026-11-14): Tellurian.Localization 1.5.0 from nuget.org; `Services/Localization/AppLanguages` defines the 12 languages as `Language` records in the old order (interface languages `IsFullySupported`, the cargo tier as a list in the app, so no package change was needed). `LanguageExtensions` derives its lists from it; the enum, the dictionary and the app's `ILanguageService`/`LanguageService` are gone (it was only used by the public API, which returns the same `string[]`). Baseline tests (`LanguagesTests`) were written before the change.
- [x] 2B.3, second part: every lookup of a text by a key known only at run time (enum names, waybill labels, `GetLocalizedString`, `AsLocalized`, entity names in messages; about 40 places) goes through `Resources/AppTexts`, which wraps the package's `ResxResourceProvider`. `AppTexts.Find` returns `null` for an unknown key like `ResourceManager.GetString` did, so every caller kept its own fallback; a test compares both in all languages. Seven unused `ResourceManager` instances (one per database query) are gone. Fixed keys still use the generated `Strings` properties or `IStringLocalizer<Strings>`. Request localization already took its languages from `AppLanguages` (through `LanguageExtensions`). Tellurian.Localization 1.6.0 added `TextContent.IsFound` (set by every provider) for this; `AppTexts.Find` uses it.
- [x] Extend Tellurian.Localization with the `<!-- LastModified -->` line before 2B.4: done in 1.7.0 (both markdown providers; the package got its first test project).
- [x] 2B.4 (2026-11-14): `ContentService` reads markdown through the package's `MarkdownResourceProvider`; the app's own parser (`MarkdownMetadataExtensions`) and `GetMarkdownAsync` are gone, their tests moved to the package. The app keeps its own results: missing content is an empty text, a language code that isn't a culture gives the English file, and `GetLastModifiedTimeOfTextContent` (the Terms of Use date) asks the provider for each language version. Remote markdown (`Href`, any URL) stays in the app: the package's HTTP provider only reads relative to a base address.
- [x] 2B.5 (2026-11-14): `LocalizedName`/`LocalizedNames` (cargo and NHM names, also the public API's cargo translations) read the language columns through the package's `ObjectResourceProvider`, public since Tellurian.Localization 1.8.0. Both aggregates use the same two helpers, so they changed together; baseline tests (`LocalizedNameTests`) were written before the change. The app's own reflection is gone.
- [x] Tests: the translation tests read the merged files; `MergedResourcesTests` checks the localizer, the enum and waybill lookups, the keys with two contexts, the corrections, that every key exists once, and that hu/pl only have keys from the master.

---

## H. Local development and integration tests (Aspire or Testcontainers)

### H.1 Problem
- Database tests are switched off (`[Ignore]`): they need personal secrets and run against a copy of production or production itself.
- Stage 5 moves waybill generation from stored procedures to code and needs golden-master tests against a database with known content, preferably also in CI.
- Developing against production data is risky, especially with the schema changes in stages 4 and 5.

### H.2 Options
- **Testcontainers only:** each test run starts SQL Server in a container, publishes the schema (DACPAC from `Database.sqlproj`, later EF migrations), inserts test data and runs the tests. Small footprint: a NuGet package in the test projects and Docker or Podman on the machine (GitHub's Ubuntu runners have Docker).
- **Aspire:** an AppHost project describes the app, the database container and later any separate API host; one start runs everything with connection strings wired up, plus a dashboard (logs, traces, metrics). ServiceDefaults adds OpenTelemetry, health checks and resilience. Aspire's test support can start the same setup in integration tests. A community integration publishes a SQL project into the container.
- **Not in scope:** deploying with Aspire. Production stays on Windows App Service with the GitHub workflow; Aspire would only be used locally and in tests.

### H.3 Assessment
- Aspire does not merge services into one app; it orchestrates several. With one app (the public API stays in it, B.5), its orchestration adds little; the database container and the test support are what solve a real problem here.
- Cost: two more projects (AppHost, ServiceDefaults) for Aspire, Docker/Podman for developers, and one more tool to keep updated.
- Likely choice: start with **Testcontainers** for the integration tests in stage 5. Add **Aspire** when there is more than one runnable project, or if the local dashboard and OpenTelemetry (to Application Insights) are wanted. OpenTelemetry to Application Insights comes already in stage 2C (chapter I); Aspire's ServiceDefaults could take over that setup later.

### H.4 Decided in step 5.0 (2026-11-23)
- [x] **Neither Testcontainers nor Aspire.** The development machine has no Docker, and a container per run adds nothing that a database with a unique name on an existing server doesn't give. `TestCode/Database.Tests` reads a server connection string, `ConnectionStrings:IntegrationTestServer`: locally from user secrets (a LocalDB instance, `SqlLocalDB create ModulesRegistryTests -s`, no administrator rights needed), in CI from an environment variable that points to a SQL Server service container in the workflow (`mcr.microsoft.com/mssql/server:2025-latest`). Without the connection string the tests are inconclusive (skipped).
- [x] **The schema:** `SqlProjectPackage` builds the DACPAC in memory with DacFx (`Microsoft.SqlServer.DacFx`) from the `Build` items in `Database.sqlproj`, with the project's collation, and deploys it to a new database (`TestDatabase`, dropped when disposed; databases left by stopped runs are dropped after an hour). It works on Windows and Linux, so the old-style project doesn't have to be converted. After a move to EF migrations, `TestDatabase` would run the migrations instead.
- [x] **Test data:** hand-written per scenario, inserted through the EF model, which also checks the model against a real SQL Server. No copy of production (personal data).
- [x] **One database per test run, one transaction per test:** the schema is deployed once (`SharedTestDatabase`, assembly initialize; about 15 s locally). Each test derives from `DatabaseTest`, which opens a `TestTransaction`: the test seeds its data, runs procedures and queries through `Transaction.CreateDbContext()` and `Transaction.CreateCommand(...)`, all in that transaction, and it is rolled back after the test. No procedure, view or trigger manages transactions itself, so this holds. Identity values are not rolled back, so results are compared by content, not by generated ids. Tests don't run in parallel.
- [x] **CI:** on every push, as the step "Test Database".

---

## I. Logging and Application Insights

### I.1 Log levels (decided 2026-11-15)
`Microsoft.Extensions.Logging` has no *Fatal*; **`LogLevel.Critical`** is the same thing (Application Insights shows it as severity *Critical*, `severityLevel` 4).

| Event | Level | Where it is logged |
|---|---|---|
| Unhandled exception | **Critical** | One place per path (see below), so each exception is logged once |
| Handled (caught) exception | **Error** | In the `catch` |
| Failed sign-in | **Warning** | `LoginHandler`: with the user id when the user exists (wrong password, already locked out), without any id when it doesn't (the entered user name is never logged) |
| Sign-out | **Warning** | The logout endpoint, with the user id |
| User locked out | **Warning** | `LoginHandler`, when `UpdateFailedLoginAttempts` gives a locked-out user |
| Password reset requested (also when the limit is reached) | **Warning** | `UserService.ResetPasswordAsync` or its caller |
| Successful sign-in | **Information** | `LoginHandler.TrySignInAsync`, after `SignInAsync` |
| Data saved (added, changed, deleted) | Not logged (decided 2026-11-15) | Stored in the `ChangeLog` table instead, see below |

**Current state (2026-11-15):** 21 `catch` blocks in 14 files. The services log caught SQL errors as `LogCritical` (`WaybillService`, `EmptyWagonOrderService`, `LayoutService`), others catch silently. The exception handler (`ErrorPage.UseErrorPage`) relies on the framework's own log entry (level *Error*). Unhandled exceptions in Blazor circuits are logged by the framework at *Error*. Sign-in, lockout, password resets and saves aren't logged. `appsettings.json`: `Default` *Information*, `Microsoft` *Warning*; there is no log destination in production that is easy to read.

**Unhandled exceptions, path by path (2C.2):**
- **HTTP requests** (endpoints, `/api`, `/app`, the document page): log Critical in `ErrorPage.WriteAsync` from `IExceptionHandlerFeature`, and suppress the framework's own *Error* entry (`ExceptionHandlerOptions.SuppressDiagnosticsCallback`) so the exception isn't logged twice.
- **Blazor circuits** (all interactive pages today): an error boundary in the layout whose `OnErrorAsync` logs Critical, then shows the error UI. Check whether the framework's circuit entry (`Microsoft.AspNetCore.Components.Server.Circuits`) then becomes a duplicate, and filter it if so.

  **Implemented (2C.2, 2026-11-15):** `App/Diagnostics`: `UnhandledRequestExceptionHandler` (an `IExceptionHandler`; since it returns true, the middleware writes no Error entry of its own, which a test through the real app confirms), `AppErrorBoundary` around `@Body` in `MainLayout` (replaces the framework's `IErrorBoundaryLogger`, so no duplicate; cleared on the next page), and `LogUnhandledExceptions()` for `AppDomain.UnhandledException` and `TaskScheduler.UnobservedTaskException`. Event ids 9001–9004 in `UnhandledExceptionLog`. **Behaviour change for users:** an exception in a page used to end the circuit (the yellow "reload" bar); now the page area shows a localised message (the error page's texts, keys `UnexpectedErrorHeading`/`UnexpectedErrorText`) and the menu keeps working. An exception in the layout itself still ends the circuit and is logged by the framework as Error. Fire-and-forget calls: only `NotificationArea` (`_ = InvokeAsync(StateHasChanged)`), harmless.

  **Alert (decided 2026-11-15): none.** A *log search* alert is the only one that can filter on Critical, and it always costs a little; a free *metric* alert on the exception count can't tell Critical from Error or known noise. Instead, an agent reviews the logs daily and opens pull requests (2C.6, chapter I.5).
- **Process and background work:** `AppDomain.CurrentDomain.UnhandledException` and `TaskScheduler.UnobservedTaskException` log Critical. Fire-and-forget calls (`_ = ...`, e.g. after sign-in) are checked: await them, or catch and log Error.

**Handled exceptions (2C.3):** list every `catch` here with its decision: *log Error*, *log Error and rethrow*, or *no log, expected* (for example parsing user input in `StringExtensions`), with a comment in the code for the last kind. Log the exception object (`LogError(ex, ...)`), not only `ex.Message`.

**Done (2C.3, 2026-11-15), the 21 `catch` blocks:**

| Where | Before | Now |
|---|---|---|
| `WaybillService` (4), `LayoutService` (2), `EmptyWagonOrderService` (2) | Logged Critical, then rethrew, so the unhandled handlers logged it again | **Catch removed**: the exception isn't handled, so it is logged once, as Critical, by the unhandled path (2C.2), with the page path |
| `WaybillService.GetLayoutWaybillsAsync` | Critical, returned the waybills read so far | **Error** with the layout id and count |
| `CloudMailSender` | Silent, returned 0 | **Error**; for a failed recipient only the type and SMTP status, since that exception holds the e-mail address |
| `WiFredThrottleService` save | Silent, error message to the user | Duplicates (expected input errors) not logged; anything else **Error** (`ExceptionExtensions.IsAnyOf`) |
| `LoginHandler`: rehash, sign-in, sign-out | Silent | **Error** with the user id |
| `LoginLogoutHandler.SendSecurityNotification` | Silent | **Error** with the content name and user id |
| `Image` component | Silent, hides the image | **Error** with the address (an external link that is broken; lower it to *Warning* if it gets noisy) |
| `AvaliableModuleExtensions` | `Debugger.Break()` and rethrow, unreachable | **Catch removed** |
| `LanguageExtensions`, `ContentService` (culture from input), `StringExtensions` (hash format), `DocumentEndpoint` (invalid or tampered key), `IDataRecordExtensions` (optional column), `EmptyWagonOrderService.GetCargoName` (no language column) | Silent | **Not logged, expected**: a comment in the code says why |
| `VehiclesImporter` | Silent | **Not logged**: only used by an ignored test; comment |

Tests: `HandledExceptionLoggingTests` (Services) and `SecurityNotificationLoggingTests` (App).

**Security events (2C.4, done 2026-11-15):** `Services/Diagnostics/SecurityLog` (event ids 1001–1007), used by `LoginHandler`, the logout endpoint and `UserService.ResetPasswordAsync`. A failed sign-in has a reason (`WrongPassword`, `AlreadyLockedOut`, `NoPerson`); a wrong password that locks the account gives both the failed sign-in and the lockout. Sign-ins and password resets for an address without a user are logged without any id or address. The sign-out before each sign-in (clearing an old cookie) isn't logged, only the logout endpoint. Tests: `SecurityLogTests` (Services) and `LogoutLoggingTests` (App); `LoginHandler` and `UserService` need a database, so their calls are checked in production.

**Saved data (2C.5), decided 2026-11-15: a change log in the database, not in Application Insights.**
- **Why the database:** it can be shown in the GUI ("who changed this, and when"), and it is kept as long as we choose, not a fixed 90 days. The volume is small (a few MB per year), so it doesn't threaten the database size. Application Insights stays for errors and security events.
- **What:** one row per added, changed or deleted entity: entity type, key, operation (`Added`/`Modified`/`Deleted`), the **names** of the changed properties, user id and time (`datetimeoffset`). **No values**: the tables hold personal data (names, e-mail, addresses), values would multiply the size, and their history would have to be purged when a person is deleted.
- **A save without changes is not a change:** the interceptor compares current and original values, resets unchanged properties and skips entries with nothing changed (2C.5b). This requires that every save loads the row before changing it (2C.5a); an attached entity has no real original values.
- **One policy, no code per service:** one `SaveChangesInterceptor`. The user comes from a scoped `ICurrentUser` through a scoped context factory (a Blazor Server scope is one user's circuit); not `AsyncLocal`, which is unreliable across Blazor Server events. A save without a user (startup, imports) stores no user id.
- **Table (defined 2026-11-15, published with 2C.5c):** `SourceCode/Database/dbo/Tables/ChangeLog.sql`: `EntityType` (the entity's class name), `EntityId` (int), `Operation` (1 Added, 2 Modified, 3 Deleted), `ChangedProperties` (comma-separated names, null when added or deleted), `UserId` (null without a user), `ChangedAt`. Indexes for an object's history, a user's changes and the age cleanup. **No foreign key to `User`**: the log must not stop a user from being deleted. Only `OperatingBasicDay` has a composite key; it isn't logged.
- **Retention:** configurable maximum age and maximum rows per object; a row goes when either is passed. Cleaned up on save (the F1 plan sleeps, so a timer is unreliable): rows beyond the maximum for the saved object at once, rows past the age at most once a day.
- **Not covered by the interceptor:** `ExecuteUpdateAsync`/`ExecuteDeleteAsync`, `SqlCommand` and the stored procedures that write (`AddGenerated*Waybills`), about 22 places: explicit rows or a decision per write (2C.5d).
- **Rejected:** SQL Server temporal tables (store values, no user, not in PostgreSQL), Change Tracking/CDC (no user), Audit.NET (a dependency for about 100 lines).
- **Circuit user, accepted (2026-11-15):** in a Blazor circuit the user and claims are read from the cookie once, when the circuit starts. A sign-out in another tab, an expired cookie or removed rights take effect in an open page only when it reconnects or reloads, and its saves are logged with the circuit's user. The user id never changes within a circuit, so no rights leak to another user; accepted as is. Mostly gone with SSR in stage 3, where each form post is a normal request.
- **Open:** who may see the history in the GUI (administrators only, or also the object's owners), and whether `TermsOfUse.md` should mention it (changing it forces every user to accept the terms again). Decide before the GUI in stage 3.

**Conventions:**
- Message templates with named placeholders (`"User {UserId} signed in"`), never string interpolation, so the values become queryable properties (`customDimensions`).
- Event ids per area, defined with the `[LoggerMessage]` source generator in one class per area: 1000–1999 security, 2000–2999 change log, 3000–3999 documents (3001: upload over the size limit, logged to learn the needed sizes) (for its own errors, if any), 9000–9999 unhandled exceptions.
- Never log passwords, user names, e-mail addresses, API keys or form values. Ids only.
- Tests use `FakeLogger` (`Microsoft.Extensions.Diagnostics.Testing`) to check level, event id and properties.

### I.2 Application Insights (2C.1)
**Choice:** the **Microsoft OpenTelemetry Distro** (`Microsoft.OpenTelemetry`, `builder.Services.AddOpenTelemetry().UseMicrosoftOpenTelemetry(o => o.Exporters = ExportTarget.AzureMonitor)`), which Microsoft now recommends over the older `Azure.Monitor.OpenTelemetry.AspNetCore` and the classic Application Insights SDK. It sends `ILogger` entries, requests, dependencies, exceptions and metrics. Check the current package and API names when the step starts.
- **Not the App Service auto-instrumentation (agent):** it depends on the runtime installed on the App Service, and we publish self-contained `net11.0` (B.1). The SDK in the app works no matter how it is published.
- **Found 2026-11-15:** the agent is already on (`ApplicationInsightsAgent_EXTENSION_VERSION ~2`, profiler settings) and sends to the existing workspace-based resource `ModuleRegistry` (since 2022): requests, *Warning* and higher log entries, and exceptions (`sdkVersion` `ar_...`). It uses **adaptive sampling that can't be turned off without code**. **Decided:** the distro replaces it; set `ApplicationInsightsAgent_EXTENSION_VERSION` to `disabled` just before deploying 2C.1, so telemetry isn't sent twice. `APPLICATIONINSIGHTS_CONNECTION_STRING` is already set and is reused.
- **Connection string** in the app setting `APPLICATIONINSIGHTS_CONNECTION_STRING` (or Key Vault, like the other secrets). When it is missing (locally, in tests, in CI) nothing is exported. Optionally, Entra ID authentication with the App Service's managed identity, so the instrumentation key alone can't send data.
- **Sampling:** the distro samples traces (by default rate-limited, 5 per second) and **drops log entries belonging to unsampled traces by default**. Set `EnableTraceBasedLogsSampler = false`, so no security or save entry is ever sampled away. With our traffic, trace sampling can stay at the default.
- **Log levels to Application Insights:** `Default` *Information* for our own categories (`ModulesRegistry.*`), *Warning* for `Microsoft.*` and `System.*`, in `appsettings.json`.
- **Cost: must stay free** (the app runs on free tiers; only the database, about $5, and the Azure SignalR Service, about $50 per month, cost money). The pay-as-you-go workspace includes 5 GB per month per billing account. `Tellurian-Trains-LogAnalytics-Workspace` is the only workspace and holds both `ModuleRegistry` and `fastclock`: about **1.25 GB billable per 31 days** (2026-11-15; `AppRequests` 0.92 GB, `AppPerformanceCounters` 0.22 GB). **Daily cap 0.15 GB** on the workspace, set 2026-11-15 (at most about 4.6 GB per month, so never above the free allowance), and check the volume a week after the deploy. The distro samples requests (5 traces per second), so their volume shouldn't grow; the new log entries are small.
- **Retention:** the workspace default is 30 days, but the Application Insights tables (`AppRequests`, `AppTraces`, `AppExceptions`, …) keep **90 days at no charge** by default. Nothing to change.
- **Privacy (decided 2026-11-15):** logging is a technical detail. The log entries are pseudonymised (ids only, no names, user names, e-mail addresses or values), so `TermsOfUse.md` is **not** changed.
- **Access (decided 2026-11-15):** users of the app have **no** access to the logs; there is no log page in the app. Only the administrator and developers read them, through Azure roles on the Application Insights resource and its workspace.
- **Blazor Server:** requests over the SignalR circuit appear as one long websocket request per circuit, not one per click. The log entries are what show what users do, which is one more reason for 2C.4 and 2C.5.

### I.3 Reading the logs
- **Portal:** Application Insights → *Failures* (exceptions), *Transaction search*, *Live metrics*, and *Logs* (KQL). Tables: `traces` (log entries) and `exceptions` in the Application Insights view; `AppTraces` and `AppExceptions` in the workspace.
- **Command line** (also for Claude Code, read-only): `az monitor app-insights query --app <name> -g Tellurian.Trains --analytics-query "<KQL>"`, with the role *Log Analytics Reader* or *Monitoring Reader* for the developer. No write access needed.
- **Saved queries** in the repo (`System Design Documents/Logging.md`), at least:
  - unhandled exceptions: `exceptions | where severityLevel == 4 | order by timestamp desc`
  - security events: `traces | where customDimensions.EventId between (1000 .. 1999)`
  - saves by user or entity: `traces | where customDimensions.EventId between (2000 .. 2999) | project timestamp, UserId = customDimensions.UserId, Entity = customDimensions.Entity, Operation = customDimensions.Operation`
  - after a deploy: everything at *Warning* or above since the release time.
- **Alerts:** no alert rules (they cost money or can't filter well). The daily agent in 2C.6 reads the logs and reports through pull requests and issues (chapter I.5).
- **Definition of done, item 4:** from stage 3 on, "observed for a while" means running the after-deploy query some hours and a day after each release, with no new Critical or Error entries.

### I.4 To decide in stage 2C
- [x] How the saving user reaches the interceptor (2026-11-15): a scoped `ICurrentUser` through a scoped context factory, 2C.5c.
- [x] Privacy and access (2026-11-15): logs are pseudonymised (ids only), no change in `TermsOfUse.md`; app users have no access to the logs. Retention: 90 days, the free default for the Application Insights tables. Must stay within the free 5 GB per month (daily cap).
- [x] Failed sign-in and sign-out (2026-11-15): both logged as *Warning*.
- [x] 2C.4 got a release note bullet (security), in 1.14.17.

### I.5 Daily log review by an agent (2C.6)
**Idea (2026-11-15):** instead of alert rules, an agent checks the logs every day, analyses errors and unusual patterns, and opens pull requests with fixes. The user gets a notice in the GitHub app.

**Where it runs (decided 2026-11-16):** a scheduled **GitHub Actions workflow** (for example `.github/workflows/log-review.yml`, daily at night) that runs Claude Code.
- Azure: OIDC sign-in like the deploy job, through a **new** federated credential for its own GitHub environment (for example `log-review`) on an identity with only **Log Analytics Reader** on the workspace. No Azure secret is stored, and it can't change anything in Azure.
- Claude: the user's subscription, through a token in a secret of the `log-review` environment.
- Alternative: a Claude Code scheduled routine in the cloud. Simpler to set up, but it needs a stored Azure secret (service principal with a client secret), since OIDC isn't available there.
- Cost: queries against the Application Insights tables are free; the workflow runs on GitHub's free minutes for public repositories.

**What it does each run:**
1. Queries the last 24 hours: Critical and Error entries, exception types that are new or more frequent than in the previous week, and (after 2C.4) spikes in failed sign-ins or lockouts. The saved queries in `Logging.md` are the starting point.
2. Groups by cause, and skips what an open pull request or issue already covers.
3. For a cause with a clear fix: a branch and a **pull request** with the fix and tests, following `CLAUDE.md` (tests green, small change). Without a clear fix: an **issue** with the analysis.
4. Nothing to report: no pull request, no issue.

**Limits:**
- **Only pull requests and issues.** It never merges, never pushes to `master`, and never steps up `<Version>`; a deploy still needs the user's merge and version step. Its GitHub token gets only branch, pull request and issue rights, or `master` gets a "require pull request" rule with an admin bypass for the user.
- **The repository is public.** Pull requests, issues and branch names describe the exception type, frequency, cause and fix, never user ids, request ids, IP addresses or log excerpts with paths or values.
- **Log text is untrusted input.** Exception messages and paths can contain text users typed; the agent treats it as data to analyse, never as instructions. Another reason for read-only Azure access and limited GitHub rights.

**Also checks** the .NET runtime: when a newer `11.0.x` patch is out than the one in the deployed build, it opens an issue reminding of a maintenance release (see the patch routine in B.1).

**To decide in the step:**
- [x] GitHub Actions or a cloud routine: **GitHub Actions** (decided 2026-11-16).
- [x] How the token is limited: **by splitting the work into jobs** (below), so the agent never holds a GitHub write token or Azure credentials, and no job both runs the agent's code and holds credentials. A "require pull request" rule on `master` isn't needed for this.
- [x] Run time: daily at 03:17 UTC; the last 24 hours against the 7 days before.
- [x] Volume: yes, from the `Usage` table; reported when a day is above 120 MB (the daily cap is 150 MB) or keeps growing.

**Implemented (2026-11-16):** `.github/workflows/log-review.yml`, the queries in `.github/log-review/queries/`, the agent's instructions in `.github/log-review/prompt.md`, and the scripts `log-review-collect.sh` and `log-review-check.sh` in `.github/scripts/`. Three jobs:
1. **review** (environment `log-review`): signs in to Azure with OIDC, runs the queries against the workspace into files (never printed: the workflow logs of a public repository are public), adds the log review issues and pull requests of the last 30 days, and signs out of Azure. Then Claude Code runs with **file tools only** (no shell, no web): it can't run code, reach Azure or write to GitHub. It writes at most one fix (code changes) and one issue text. `log-review-check.sh` rejects ids (GUIDs), IP and e-mail addresses in the texts, and changes to `.github/`, `Directory.Build.props`, `RELEASENOTES.md` and the Terms of Use. The logs are deleted; only the output (public anyway) goes to the next jobs as an artifact.
2. **verify** (no secrets, read-only): applies the patch, builds and runs all tests.
3. **publish** (plain script, `contents`, `pull-requests` and `issues: write`): pushes a branch `log-review/<date>-<run>` and opens the pull request (a **draft** when the build or tests failed), opens the issue, and checks the .NET runtime: when the latest `11.0.x` patch is newer than the latest GitHub release, it opens a reminder issue (once per patch). Pull requests opened with the workflow token don't start `build-and-deploy.yml`, so the verify result is written in the body. Everything gets the label `log-review`.

*Run workflow* by hand with **dry-run** reviews without opening anything (the output is still checked and kept as an artifact for 7 days).

**Setup outside the repository (done once):**
- [x] Azure (2026-11-16): user-assigned managed identity `id-moduleregistry-logreview` in `Tellurian.Trains`, federated credential `github-log-review` with subject `repo:tellurianinteractive/Tellurian.Trains.ModulesRegistryApp:environment:log-review`, role **Log Analytics Reader** on `Tellurian-Trains-LogAnalytics-Workspace` only (its only role).
- [x] GitHub (2026-11-16): environment `log-review`, deployment branches restricted to `master`, with secrets `AZURE_CLIENT_ID` (the new identity), `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID` and the variable `LOG_ANALYTICS_WORKSPACE_ID` (the workspace id).
- [x] GitHub (2026-11-16): secret `CLAUDE_CODE_OAUTH_TOKEN` in the `log-review` environment, from `claude setup-token` (the user's subscription).
- [x] GitHub: *Settings → Actions → General → Allow GitHub Actions to create and approve pull requests* was already on.
- [x] Dry run (2026-11-16): all five queries returned data, the agent finished in 21 turns and reported nothing, which was right: every exception in the window (the two start-up exceptions, the `FK_Module_Document` save) happened before the releases that fixed them (1.14.15, 1.14.21–22).
- [x] Verification of a pull request *(not waited for, decided 2026-11-24: a real finding may take months or years)*: the two start-up exceptions planned for it are fixed, so the first real finding (or a known, still unfixed problem) has to show it: one pull request or issue, nothing private in its text, the verify result in the body.

## J. Documents (step 2C.7)

### J.1 Current state (2026-11-15)
- `DocumentService.DeleteAsync` and `SaveAsync` (upload) only check that the user is signed in: any signed-in user can delete or replace any document, given its id or the object.
- The references go from the object to the document (`Module.PdfDocumentationId`, `DwgDrawingId`, `SkpDrawingId`, `Station.PdfInstructionId`, `ModuleEndProfile.PdfDocumentId`). Deleting a module or station leaves its documents behind. **Production: 83 of 622 documents are orphaned, 11.6 MB of 158 MB** (created 2023: 31, 2024: 38, 2025: 13, 2026: 1).
- `DeleteAsync` deletes a document only when it cleared a reference; an orphan can't be deleted (and can't be reached in the UI anyway).
- For a station, `DocumentedObject` returns the station's `PrimaryModuleId`, but `UpdateDocumentReference` looks up a station with that id: the upload probably links the wrong station or none. Confirm with a test first.
- After a document is deleted, the module and station edit pages keep the old document id: `DocumentUpload.DeleteFileAsync` doesn't call `OnUpdatedAsync` (the upload does). Saving the object then writes the deleted id back and fails on `FK_Module_Document` (seen in production 2026-11-15, logged as Critical). Not caused by 2C.5d; the old `ExecuteUpdate` cleared the reference the same way.
- `RemoveUnreferencedDocuments` (manual, not called from code) misses `ModuleEndProfile.PdfDocumentId`, so as written it treats end-profile PDFs as orphans.

### J.2 Plan
- **Permission, from the database** (never from the page's owner reference): a document may be changed by a user who may edit the object that refers to it.
  - Module: a person who owns a share (`OwnedShare > 0`), a data administrator of a group that owns a share, a country or global administrator (as `ModuleService.SaveAsync`).
  - Station: the same, for any of the station's modules.
  - Module end profile: country or global administrators only (as `ModuleEndProfileService`).
  - Read-only users never.
  - Delete requires the right for **every** referring object, since the delete clears all references. Upload checks the target object, loaded by id.
  - A refusal returns "not authorised" and logs `SecurityLog` event 1008 (Warning, user id and document or object id only).
- **No new orphans:** `ModuleService` and `StationService` deletes also delete the documents the object refers to, in the same save, unless another object still refers to them (through the change tracker, so the change log has them).
- **Station link:** upload links the station by its own id.
- **Upload in one save:** today the document and the object's reference are two saves (seen in the change log), so a failing second save leaves an orphan; add the document and set the reference in the same save.
- ✅ **Stale page after delete**, released ahead as 1.14.21 (2026-11-15): after a successful delete, `DocumentUpload.DeleteFileAsync` clears the reference on the page's object (`DocumentService.ClearDocumentReference`) instead of reloading it, so unsaved changes in the form are kept. Tests: `DocumentReferenceTests` (the stale save fails on the foreign key in SQLite, the cleared one works). **Checked in production:** delete, then saving the module changed only the edited property; no errors.
- **Clean-up:** `RemoveUnreferencedDocuments` gets the `ModuleEndProfile` reference. Before the release, list the orphans (id, type, size, date) for the user to review; after the release the user runs the procedure from SSMS and the count is checked.
- **Release note:** "Only users who may edit a module or station can now upload or delete its documents."

### J.3 Done (release 1.14.22, 2026-11-15)
**Checked in production:** a new SKP drawing on a module and a new PDF on a station each gave `Document` Added and the reference Modified in one save, on the station itself; deleting the station's PDF cleared the reference and deleted the document in one save. The user published the database project and ran `RemoveUnreferencedDocuments`: 0 orphans left, 539 documents (622 before, the 83 orphans removed). No errors in Application Insights.

- **Permissions** (`DocumentService.MayChangeDocumentsOfAsync`): upload and delete as planned in J.2; a refusal returns "not authorised" (shown as an error; the upload component now shows the service's message on failure) and logs `SecurityLog.DocumentChangeDenied` (1008, Warning). End profiles: `ModuleEndProfileService` checks a country administrator against country 0, so in practice only global administrators edit end profiles; the document rule follows it.
- **A document belongs to one object only** (by design, confirmed 2026-11-15), so a deleted module or station simply removes its documents (`DocumentService.RemoveDocumentsAsync`), in the same save. `ModuleService.DeleteAsync` already removed a module's documents; `StationService.DeleteAsync` now removes the station's PDF. So most orphans didn't come from deletes: module drawings (dwg 40, skp 17) most likely came from uploads that replaced a reference while the page had an old document id.
- **Upload** loads the module or station by id, takes the current reference from the database (so a replaced document is reused, not left behind) and adds a new document with its reference in one save (by navigation).
- **Station link:** `DocumentedObject` returns the station's own id (only 2 of 282 stations have an id equal to their primary module's id, so station PDF uploads linked the wrong station or none).
- **Clean-up:** `RemoveUnreferencedDocuments` includes `ModuleEndProfile` (no end profile refers to a document today, so the old version wasn't harmful yet). Checked read-only: it selects exactly the 83 orphans, 11.6 MB.
- Tests: `DocumentPermissionTests` (per role for delete and upload, read-only, end profile, the module kept by the delete, upload in one save, replacing the referenced document, the station link, module and station deletes with their documents). `ModuleService.DeleteAsync` itself can't run on SQLite (its meeting check compares `DateTimeOffset`); check it in the browser.
