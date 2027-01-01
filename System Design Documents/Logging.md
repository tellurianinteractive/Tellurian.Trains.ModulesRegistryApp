# Logging

How the app logs, where the logs go, and how to read them. Background and decisions: `Migration.md`, chapter I.

## Where the logs go
- **Production:** Application Insights resource `ModuleRegistry` (resource group `Tellurian.Trains`), stored in the Log Analytics workspace `Tellurian-Trains-LogAnalytics-Workspace`. The app sends through the Microsoft OpenTelemetry Distro (`App/Diagnostics/ApplicationInsights.cs`), turned on by the App Service app setting `APPLICATIONINSIGHTS_CONNECTION_STRING`. The App Service's codeless Application Insights agent, Profiler and Snapshot Debugger are **not used** (their app settings were removed 2026-11-15); turning the agent on again would send everything twice. The app is self-contained, so App Service add-ons that need a framework-dependent app (such as the *ASP.NET Core Logging Integration* site extension) don't work and must not be installed.
- **Locally, in tests and in CI:** no connection string, so nothing is sent. Logs go to the console and the debug output.
- **Who can read them:** only the administrator and developers, through Azure roles (*Log Analytics Reader* or *Monitoring Reader* is enough). App users have no access.

**EF Core sensitive data logging** (parameter values, which may be personal data, in logs and exception messages) is off, also in Development, since development may use the production database. Turn it on only while debugging, with `"EnableSensitiveDataLogging": true` in user secrets; it is never on outside Development (`App/Program.cs`).

## Cost (must stay free)
The workspace includes 5 GB per month for free; the whole workspace (also `fastclock`) used about 1.25 GB per month in November 2026. A daily cap of 0.15 GB on the workspace keeps it below the free allowance. Application Insights tables keep data 90 days at no charge. If the volume grows, look at *Usage and estimated costs* on the workspace before changing anything else.

## Log levels
| Level | Used for |
|---|---|
| Critical | Unhandled exceptions ("Fatal") |
| Error | Handled exceptions |
| Warning | Failed sign-in, sign-out, lockout, password reset, document change refused, upload over the size limit, a failure shown to a user |
| Information | Successful sign-in, call to `/api` or `/mcp` with a valid API key, scheduled task started and completed |

Steps 2C.2–2C.5 add these entries; until then the levels are as the code had them.

**Unhandled exceptions** (event ids 9001–9005, `App/Diagnostics/UnhandledExceptionLog.cs`):

| Event id | Where | Logged by |
|---|---|---|
| 9001 | An HTTP request (endpoints, `/api`, `/app`, documents) | `UnhandledRequestExceptionHandler`, which also shows `error.html` |
| 9002 | A page or one of its components (the Blazor circuit) | `AppErrorBoundary` in `MainLayout`, which shows a message in the page area |
| 9003 | The process (`AppDomain.UnhandledException`) | `UnhandledExceptionLogging` |
| 9004 | A background task nobody awaited (`TaskScheduler.UnobservedTaskException`) | `UnhandledExceptionLogging` |
| 9005 | The database didn't answer in a request, after the retries of opening a connection (`Data/Resilience`); logged as **Error**, not Critical | `UnhandledRequestExceptionHandler`, which answers 503 with `unavailable.html` or, for `/api`, `/app` and `/mcp`, problem details |

Only the path is logged, never the query string (it can hold an API key).

**Database connection events** (event ids 7000–7999, `Data/Resilience/ConnectionRetryLog.cs`):

| Event id | Level | Event |
|---|---|---|
| 7001 | Warning | Opening a connection to the database failed and is tried again: SQL error number (-2 and 258 are timeouts), the number of the retry, the most retries and the delay before it in ms. When a retry succeeds this is the only trace of the failure, and the user only sees a slow page (a timed-out attempt takes 15 seconds). A few now and then are expected; many in a day are not. When every attempt fails, 9005 follows in a request. |

**Security events** (event ids 1001–1012, `Services/Diagnostics/SecurityLog.cs`):

| Event id | Level | Event |
|---|---|---|
| 1001 | Information | User signed in |
| 1002 | Warning | Sign-in failed for a user (reason: `WrongPassword`, `AlreadyLockedOut`, `NoPerson`) |
| 1003 | Warning | Sign-in failed for an address that has no user (no id, no address) |
| 1004 | Warning | User signed out (the logout link) |
| 1005 | Warning | User locked out after too many failed sign-ins |
| 1006 | Warning | Password reset requested (with the request number and whether the limit is reached) |
| 1007 | Warning | Password reset requested for an address that has no user (no id, no address) |
| 1008 | Warning | Upload or delete of a document refused: the user may not edit the module or station |
| 1009 | Warning | An IP address blocked from `/api` and `/mcp` for a week after two calls without a valid API key (with the end of the block; no address) |
| 1010 | Warning | An MCP request rejected by the rate limit (per API key or per IP address; neither is logged) |
| 1011 | Information | A call to `/api` with a valid API key (user id; never the key, which is the user's object id) |
| 1012 | Information | A request to `/mcp` with a valid API key (user id) |
| 1013 | Warning | The block of an address (1009) lifted: by the user's own call with a valid API key, or by an administrator (both user ids; no address) |

**Document events** (event ids 3000–3999, `Services/Diagnostics/DocumentLog.cs`):

| Event id | Level | Event |
|---|---|---|
| 3001 | Warning | Upload refused because the file is over the size limit: document kind (`DwgDrawing`, `PdfDocumentation`, `SkpDrawing`, `PdfInstruction`), file size and limit in kB, user id, module or station id. Logged only for users who may upload, to learn what sizes are needed (SKP drawings can often be shrunk by purging unused objects). |

**Cargo type events** (event ids 6000–6999, `Services/Diagnostics/CargoLog.cs`): cargo types that users add through the MCP server (`add_cargo_type`, any signed-in user), to review what is added and what is refused.

| Event id | Level | Event |
|---|---|---|
| 6001 | Information | Cargo type added: cargo type id, English name, NHM code, user id |
| 6002 | Warning | Cargo type refused: proposed name (English, or the first given), NHM code as given, user id and the reasons (`NameMissing`, `NameTooLong`, `SameNameExists`, each with its language, `SimilarCargoTypeExists` (similar names in every language), `NhmCodeMissing`, `NhmCodeUnknown`, `DefaultClassesTooLong`). Expected: the AI assistant then tells the user why. |

The proposed name is logged, an exception to logging only ids: it is the name of goods, at most a few dozen characters.

**Failures shown to users** (event ids 4000–4999, `App/Diagnostics/FailureLog.cs`): every time a page tells a user that something failed, so that unexpected failures are seen even when no exception is thrown.

| Event id | Level | Event |
|---|---|---|
| 4001 | Warning | A failure message on the page: `ActionMessage` with `AlertType` `stop` or `error` (path, message key, user id) |
| 4002 | Warning | A failure message set for the page after a redirect: `SetFlashMessage` with level `Error` (method, path, message key, user id) |
| 4003 | Warning | *No information* shown by `ContentView`: the markdown content wasn't found or is empty (path, content name shortened to 100 characters, language, user id). Content names are found whatever their case; this points to a missing file or a broken link. |

Only the message's resource key is logged (`AppTexts.KeyOf` finds the key of a translated text), never the text: a text with values filled in, such as an address, is logged as `UnknownText`. Some failures are the user's own (`NotAuthorized`, a name already in use); keys such as `SaveFailed`, `DeleteFailed` and `UnknownText`, or many failures on one page, point to a fault.

`appsettings.json`: our own categories (`ModulesRegistry.*`) from *Information*; `Microsoft.*`, `System.*` and `Azure.*` from *Warning* (`Microsoft.Hosting.Lifetime` from *Information*, for start and stop). Log entries hold ids only: no names, user names, e-mail addresses, passwords or form values.

## Reading the logs
**Portal:** Application Insights `ModuleRegistry` → *Failures*, *Transaction search*, *Live metrics* and *Logs*. In *Logs* the tables are `requests`, `traces` (log entries), `exceptions` and `dependencies`; in the workspace the same data is in `AppRequests`, `AppTraces`, `AppExceptions` and `AppDependencies`.

**Command line** (needs `az extension add -n application-insights`):

```bash
az monitor app-insights query -g Tellurian.Trains -a ModuleRegistry --offset 24h --analytics-query "exceptions | summarize count() by type"
```

The Azure CLI can reject queries with `name = expression` in `summarize` from Git Bash ("BadArgumentError"); use unnamed aggregates (`count()`, `max(timestamp)`) or run it from PowerShell.

### Saved queries
Unhandled exceptions (severity 4 = Critical):
```kusto
exceptions
| where severityLevel == 4
| project timestamp, EventId = tostring(customDimensions.EventId), type, outerMessage, Path = tostring(customDimensions.Path), Page = tostring(customDimensions.Page), operation_Id
| order by timestamp desc
```

Everything at *Warning* or above since a deploy (set the release time):
```kusto
let since = datetime(2026-11-15T12:00:00Z);
union traces, exceptions
| where timestamp > since and severityLevel >= 2
| summarize count() by itemType, severityLevel, cloud_RoleInstance, tostring(customDimensions.CategoryName)
```

Which SDK sends (the distro, not the agent's `ar_...`):
```kusto
union requests, traces, exceptions
| where timestamp > ago(1h)
| summarize count() by itemType, sdkVersion
```

Volume per day, to compare with the free allowance:
```kusto
union *
| where timestamp > ago(7d)
| summarize MB = sum(_BilledSize) / 1000000 by bin(timestamp, 1d)
```

Security events per day and type (many 1003 or 1002 in a short time can mean someone is guessing passwords):
```kusto
traces
| where timestamp > ago(7d)
| extend EventId = toint(customDimensions.EventId)
| where EventId between (1000 .. 1999)
| summarize count() by bin(timestamp, 1d), EventId
| order by timestamp desc
```

Successful authentications per month, kind and user (1001 sign-in, 1011 API, 1012 MCP). Data is kept 90 days; the counts are also kept in the database table `UserActivity` (see *Scheduled tasks*), with no time limit:
```kusto
traces
| where timestamp > ago(90d)
| extend EventId = toint(customDimensions.EventId)
| where EventId in (1001, 1011, 1012)
| extend Kind = case(EventId == 1001, "SignIn", EventId == 1011, "Api", "Mcp"), UserId = toint(customDimensions.UserId)
| summarize Count = count() by Month = startofmonth(timestamp), Kind, UserId
| order by Month desc, Kind asc, Count desc
```

Uploads over the size limit, by kind of document (how often, and how large compared to the limit):

```kusto
traces
| where customDimensions.EventId == "3001"
| extend Kind = tostring(customDimensions.DocumentKind), SizeKb = toint(customDimensions.FileSizeKb), LimitKb = toint(customDimensions.MaxSizeKb)
| summarize count(), max(SizeKb), percentile(SizeKb, 50), any(LimitKb) by Kind
```

Failures shown to users per page and message key:

```kusto
traces
| where timestamp > ago(7d)
| extend EventId = toint(customDimensions.EventId)
| where EventId between (4000 .. 4999)
| summarize count() by EventId, Path = tostring(customDimensions.Path), MessageKey = tostring(customDimensions.MessageKey)
| order by count_ desc
```

Retried database connections, with the request that waited (when a user complains about a slow page):

```kusto
traces
| where timestamp > ago(7d)
| where toint(customDimensions.EventId) == 7001
| project timestamp, ErrorNumber = toint(customDimensions.ErrorNumber), Retry = toint(customDimensions.Retry), DelayMs = toint(customDimensions.DelayMs), operation_Id
| join kind=leftouter (requests | where timestamp > ago(7d) | project operation_Id, name, duration) on operation_Id
| project timestamp, ErrorNumber, Retry, DelayMs, name, duration
| order by timestamp desc
```

Cargo types added and refused through the MCP server, the latest first:

```kusto
traces
| where timestamp > ago(30d)
| extend EventId = toint(customDimensions.EventId)
| where EventId in (6001, 6002)
| project timestamp, Outcome = iff(EventId == 6001, "Added", "Refused"), Name = tostring(customDimensions.CargoName), NhmCode = tostring(customDimensions.NhmCode), Reasons = tostring(customDimensions.Reasons), UserId = toint(customDimensions.UserId)
| order by timestamp desc
```

Scheduled tasks, the latest runs first:

```kusto
traces
| where timestamp > ago(7d)
| extend EventId = toint(customDimensions.EventId)
| where EventId between (5000 .. 5999)
| project timestamp, EventId, Task = tostring(customDimensions.TaskName), DurationMs = toint(customDimensions.DurationMs), Summary = tostring(customDimensions.Summary)
| order by timestamp desc
```

Saved data is not logged here but stored in the database table `ChangeLog` (step 2C.5c). Global administrators read it on the page `/Administration/ChangeLog`, linked from *Administration*.

## Scheduled tasks
`ScheduledTaskRunner` (`Services/Scheduling`) runs the tasks (`IScheduledTask`, registered as scoped in `App/Program.cs`), started by the background service `ScheduledTaskHost` every 10 minutes while the app is awake, and the tasks that save what is in memory when it stops. Only in production, and only when `ScheduledTasks:Enabled` (appsettings.json) is true. The F1 plan sleeps when idle, so a task can't run at an exact time: when each task last started and completed is in the table `ScheduledTaskRun`, and a task that was due while the app slept runs once when it wakes. A failed run is tried again after an hour.

| Task | When (UTC) | Does |
|---|---|---|
| `ChangeLogCleanup` | Daily 02:00 | Deletes `ChangeLog` rows older than `ChangeLog:MaxAgeDays` |
| `MeetingCalendarImport` | Daily 03:00 | Brings the meetings of external calendars (`IMeetingCalendar`, today FREMO's `meetings.ical`) into `Meeting` (`MeetingImportService`): a meeting already there gets the calendar's id (`ExternalUid`), others are added, approved when the calendar has confirmed them and else planned, with the FREMO group of their country (created when missing), meetings the calendar confirms later are approved, meetings the calendar cancels are cancelled, and links to the calendar's site that have changed there are renewed. The summary per calendar: read, added, linked, cancelled, approved, without country, links renewed, groups created |
| `MeetingPageImport` | Daily 03:10 | Reads the pages the upcoming meetings' links lead to, on the sites with an `IMeetingPageReader` (FREMO's meeting pages and Modulsyd's forum), and keeps what they say about the theme in `MeetingPage` as Markdown, without email addresses and phone numbers (`MeetingPageImportService`). A page that can't be read keeps its earlier text. The summary: pages read and failed; many failed ones mean that a site has changed its pages |
| `ModuleLengthUpdate` | Once, with release 2.1.28 | Every module with its dimensions only in its drawing takes its length from it, as at an upload; the task can be removed when it has completed. Release 2.1.27 ran the same task once for every module with a drawing, as `ModuleDimensionsUpdate` |
| `UnreferencedDocumentCleanup` | 1st of the month 03:30 | Deletes documents that nothing refers to and that weren't changed in the last day |
| `UserActivitySave` | Every 30 minutes and when the app stops | Adds the successful authentications counted in memory (`UserActivityRecorder`) to `UserActivity`: per user, month (UTC) and kind (1 sign-in, 2 API, 3 MCP). Saves the logins to `UserLogin` (user, time, type 1 interactive, 2 API, 3 MCP): every sign-in, and the first API and MCP call of each user in each hour (UTC); the hours are remembered in memory, so after a restart the first call in that hour is a login again. The rows of both are kept until the user is deleted |

**Scheduled task events** (event ids 5001–5006, `Services/Diagnostics/ScheduledTaskLog.cs`):

| Event id | Level | Event |
|---|---|---|
| 5001 | Information | Task started (task name) |
| 5002 | Information | Task completed (task name, duration in ms, summary such as "2 unreferenced documents removed") |
| 5003 | Error | Task failed (task name, exception) |
| 5004 | Error | The tasks couldn't be run at all, for example when the database can't be reached |
| 5005 | Information | A module took its dimensions from its drawing (module id, dimensions before and after), once with each of the releases 2.1.27 and 2.1.28; expected |
| 5006 | Warning | A module couldn't take its dimensions from its drawing (module id, exception) |

`UserActivitySave` logs 5001 and 5002 every 30 minutes while the app is awake; that is expected.

## Daily log review
The workflow `.github/workflows/log-review.yml` runs every night at 03:17 UTC. It runs the queries in `.github/log-review/queries/` against the workspace (the last 24 hours against the 7 days before), and Claude Code analyses the results following `.github/log-review/prompt.md`. A cause with a clear fix becomes a pull request, the rest an issue, both labelled `log-review`; a quiet day gives nothing. When something new shows up regularly and is expected, describe it in this file, so the review learns to skip it. Design and setup: `Migration.md`, chapter I.5.