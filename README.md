# Event & Session Management System

A full-stack system for managing complex events (conferences, festivals, seminars) and their internal
schedule of **sessions** (lectures, performances, workshops). Users register to individual sessions, and the
server enforces business rules: **no duplicate registration**, **no schedule overlap**, and **valid dates**.

This README is written so you can **defend every part of the project**: it walks through the architecture,
each project, each essential file, how the business rules and caching actually work, and how to run and test it.

---

## 1. Technology stack

| Layer | Technology |
|-------|-----------|
| Backend API | ASP.NET Core Web API, **C# / .NET 8** |
| Data access | **Entity Framework Core 8**, Database-First (scaffolded from SQL Server) |
| Database | **SQL Server** (`.\SQLEXPRESS`) |
| Logging | **Serilog** (console + daily rolling file) |
| API docs / testing | **Swagger / OpenAPI** (Swashbuckle) + a **Postman** collection |
| External API | **Open-Meteo** (weather + geocoding, free, no API key) with **in-memory caching** |
| Frontend | Vanilla **HTML / CSS / JavaScript** (`fetch`), served as static files |

Every choice mirrors what the course taught (layered architecture, EF Core Database-First, the `IHttpClientFactory`
+ `IMemoryCache` weather-cache pattern, Serilog, Swagger, CORS, DTOs).

---

## 2. Architecture — three layers

The solution is split into **three projects** with a strict one-way dependency chain. This is the layered
architecture the assignment requires (Controllers → Business Logic → Data Access):

```
        HTTP request
            │
┌───────────▼────────────┐
│  WebApi (Controllers)  │  exposure only: routing, model binding, HTTP status codes
│  EventController …     │
└───────────┬────────────┘
            │ calls interfaces (IEventService …)
┌───────────▼────────────┐
│  WebApi (Services)     │  BUSINESS LOGIC: validation, rules, DTO mapping, weather+cache
│  EventService …        │
└───────────┬────────────┘
            │ calls interfaces (IEventRepository …)
┌───────────▼────────────┐
│  DATA (Repositories)   │  DATA ACCESS: all EF Core / LINQ queries, SaveChanges
│  EventRepository …     │
└───────────┬────────────┘
            │ EF Core
┌───────────▼────────────┐
│  SQL Server            │  EventSystem database (4 tables)
└────────────────────────┘
```

**Why layered?** Each layer only knows the one below it *through an interface*, so responsibilities are isolated:
controllers never touch the database, and the database code never knows about HTTP. Everything is wired with
**dependency injection** in `WebApi/Program.cs`.

**Request flow example** — `POST /api/session/5/register`:
`SessionController.RegisterUser` (reads body) → `SessionService.RegisterUserAsync` (runs the duplicate + overlap
rules) → `SessionRepository` (EF Core reads/writes) → SQL Server. If a rule fails, the service throws, the
controller catches it and returns **400** with the message.

---

## 3. Solution structure — file by file (defense brief)

```
EventSystem.sln              Solution tying the 3 projects together
global.json                  Pins the .NET 8 SDK
ManagementSystem.sql         Original schema provided by the course (kept for reference)
DATABASE/EventSystem.sql     Maintained schema + seed (5 users) — run THIS to create the DB
EventSystem.postman_collection.json   All endpoints + valid + edge-case (400) requests
GitHubLink.txt               Direct link to this repository
docs/AdvancedFeatures.*      Documentation of the 4 advanced features (PDF/MD)
README.md                    This file
```

### 3.1 `DATA/` — data-access layer (class library)

The database is the source of truth; the C# model was generated from it with EF Core Database-First
(`dotnet ef dbcontext scaffold`).

| File | What it is / how it works |
|------|---------------------------|
| `Models/User.cs`, `Event.cs`, `Session.cs`, `SessionRegistration.cs` | **Entity classes**, one per table. Each has scalar properties matching columns plus **navigation properties** for relationships (e.g. `Event.Sessions`, `Session.SessionRegistrations`, `SessionRegistration.User`). Marked `partial` so they can be re-scaffolded without losing hand edits. |
| `Models/EventSystemContext.cs` | The **EF Core `DbContext`**. Exposes `DbSet<Event/Session/SessionRegistration/User>` and configures keys, column types, the unique index on `User.Email`, and the foreign keys in `OnModelCreating`. Constructed with `DbContextOptions` so the connection string is injected from `Program.cs` (not hard-coded). |
| `Interfaces/IEventRepository.cs`, `ISessionRepository.cs`, `IUserRepository.cs` | The **contracts** for data access. Services depend on these, not the concrete classes — that is what keeps the layers decoupled and testable. |
| `Repositories/EventRepository.cs`, `SessionRepository.cs`, `UserRepository.cs` | The **only place EF Core / LINQ runs.** Examples: `EventRepository.GetAllEventsAsync` does `.Include(e => e.Sessions).OrderBy(e => e.StartDate)`; `SessionRepository.IsUserRegisteredAsync` does `.AnyAsync(...)`; `GetUserRegisteredSessionsAsync` does `.Include(...).ThenInclude(...)`. Writes go through `_context.Add/Remove` + `SaveChangesAsync()`. |

### 3.2 `WebApi/` — controllers + business logic (ASP.NET Core Web API)

| File | What it is / how it works |
|------|---------------------------|
| `Program.cs` | **Composition root.** Configures Serilog, `AddControllers`, Swagger, the `DbContext` (connection string from `appsettings.json`), registers every repository and service with `AddScoped<Interface, Impl>`, `AddHttpClient()` + `AddMemoryCache()` (for weather), and the **CORS** policy `corsapp` (the client is a different origin). Then builds the pipeline: Swagger in Development, `UseCors`, `MapControllers`. |
| `appsettings.json` | Holds the **connection string** (`Server=.\SQLEXPRESS;Database=EventSystem;Trusted_Connection=True;Encrypt=false`) and log levels. |
| `Controllers/EventController.cs` | Event CRUD, `/schedule`, add-session, and `/weather`. Thin: each action calls a service inside a `try/catch`, logs with `ILogger<T>`, and returns `Ok` / `CreatedAtAction` / `NotFound` / `BadRequest(ex.Message)`. |
| `Controllers/SessionController.cs` | Registration, registered-users list, session update/delete. |
| `Controllers/UserController.cs` | `GET /api/user` (all users, used by the client picker) and `GET /api/user/{id}/schedule`. |
| `Controllers/StatsController.cs` | `GET /api/stats`. |
| `Services/IEventService.cs` + `EventService.cs` | **Event business logic**: validates event dates and session-in-range rules, maps entities ↔ DTOs, orchestrates repositories. Holds the shared `ValidateSessionTimes` and `MapToEventDto` helpers. |
| `Services/ISessionService.cs` + `SessionService.cs` | **Registration rules** (duplicate + overlap) and session update/delete. This is the "core logic" of the assignment. |
| `Services/IUserService.cs` + `UserService.cs` | User list and personal schedule (ordered by start time, with event context). |
| `Services/IStatsService.cs` + `StatsService.cs` | Aggregates stats with LINQ `GroupBy` (events per month) and averages. |
| `Services/IWeatherService.cs` + `WeatherService.cs` | Calls **Open-Meteo** (geocode → forecast/archive), caches the result for 5 minutes, and builds clothing tips. |
| `Dtos/*.cs` | **Data Transfer Objects** — the only shapes sent over the wire. Entities are never exposed directly. Includes `EventCreateDto`, `EventUpdateDto`, `EventDto`, `SessionCreateDto`, `SessionUpdateDto`, `SessionDto`, `RegistrationRequestDto` (`{ userId }`), `UserDto`, `UserScheduleDto`, `WeatherDto`, `ClothingTipDto`, `StatsDto`, `MonthlyEventsDto`. |

### 3.3 `Client/` — frontend (ASP.NET Core Empty, serves static files)

`Client/Program.cs` is two lines of pipeline: `UseDefaultFiles()` + `UseStaticFiles()`, serving `wwwroot/`.

| File | What it does |
|------|--------------|
| `wwwroot/js/api.js` | Shared **fetch wrapper**: `apiGet/apiPost/apiPut/apiDelete`, a `handleResponse` that throws the server's message on non-2xx, plus `escapeHtml` and `formatDateTime` helpers. `API_BASE_URL = http://localhost:5234/api`. |
| `wwwroot/index.html` + `js/dashboard.js` | **Dashboard**: calls `/event/schedule` and renders every event as a card; clicking one opens `event.html?id=…`. |
| `wwwroot/event.html` + `js/event.js` | **Event details**: loads the event + its sessions (chronological), loads `/event/{id}/weather` (summary + clothing tips with shop links), lists registered users per session, and a **Register** button (pick a user → `POST /session/{id}/register`), showing success or the 400 message inline. |
| `wwwroot/admin.html` + `js/admin.js` | **Admin CRUD** for events and sessions (create / update / delete). |
| `wwwroot/stats.html` | **Statistics** page backed by `/api/stats`. |
| `wwwroot/css/styles.css` | One clean, simple stylesheet for all pages. |

---

## 4. Database schema

Four tables (`DATABASE/EventSystem.sql`). Foreign keys use **`ON DELETE CASCADE`**, and the registration table's
**composite primary key `(SessionId, UserId)`** is a second line of defence against duplicate registrations.

```
User(Id PK, FullName, Email UNIQUE)
Event(Id PK, Title, Description, StartDate, EndDate, Location, EventType)
Session(Id PK, EventId FK→Event ON DELETE CASCADE, Title, Description, SpeakerName, StartTime, EndTime, RoomName)
SessionRegistration(SessionId FK→Session, UserId FK→User, RegistrationDate, PK(SessionId, UserId))
```

Relationships: an **Event has many Sessions**; a **Session has many Registrations**; a **User has many
Registrations**. `SessionRegistration` is the **many-to-many** join between users and sessions.

Seed data: **5 users** (the 3 provided + Dana Cohen & Avi Levi added for the submission), 2 events, 3 sessions.

**Cascade-delete decision:** deleting an event deletes its sessions, and deleting a session deletes its
registrations — enforced by the SQL foreign keys and relied on by `EventService.DeleteEventAsync`.

---

## 5. API endpoints

Base URL: `http://localhost:5234`. Interactive docs at `http://localhost:5234/swagger`.

| Method | Route | Description |
|--------|-------|-------------|
| POST | `/api/event` | Create an event → 201 + created entity with its id |
| GET | `/api/event/{id}` | Event including all of its sessions |
| PUT | `/api/event/{id}` | Update an event |
| DELETE | `/api/event/{id}` | Delete an event (sessions + registrations cascade) |
| GET | `/api/event/schedule` | All events, sorted by start date |
| POST | `/api/event/{eventId}/session` | Add a session (times validated against the event range) |
| GET | `/api/event/{id}/weather` | Cached weather + clothing tips for the event |
| POST | `/api/session/{sessionId}/register` | Register a user (`{ userId }`); duplicate + overlap checks |
| GET | `/api/session/{sessionId}/user` | Users (name + email) registered to the session |
| PUT | `/api/session/{id}` | Update a session *(admin feature)* |
| DELETE | `/api/session/{id}` | Delete a session *(admin feature)* |
| GET | `/api/user` | All users (client user-picker) |
| GET | `/api/user/{userId}/schedule` | The user's registered sessions |
| GET | `/api/stats` | Totals, average participants, events per month *(stats feature)* |

Errors return the appropriate status: **400** for a broken business rule (with a detailed message), **404** when
an id does not exist.

---

## 6. Business rules (where and how)

All rules live in the **service layer** and are enforced by throwing an exception that the controller turns into a
`400 BadRequest(ex.Message)`.

1. **Valid dates** — `EventService.ValidateEventDates` (start < end) and `EventService.ValidateSessionTimes`
   (session start < end, and both inside the event's `[StartDate, EndDate]`). Used on create *and* update.
2. **No duplicate registration** — `SessionService.RegisterUserAsync` calls
   `SessionRepository.IsUserRegisteredAsync(sessionId, userId)`; if true it rejects. The DB composite PK backs this up.
3. **No time overlap** — still in `RegisterUserAsync`: it loads the user's already-registered sessions and rejects
   if any satisfies `requestedStart < existingEnd && requestedEnd > existingStart` (the standard interval-overlap
   test), across **all** events, not just the current one.

These were verified live: duplicate → 400, overlap → 400, out-of-range session → 400 (see §9).

---

## 7. Weather + caching (Open-Meteo)

`WeatherService.GetEventWeatherAsync`:
1. Builds a cache key `location|date` and checks `IMemoryCache`. **Cache HIT** returns immediately (logged).
2. **Cache MISS** → geocodes the location with Open-Meteo's geocoding API (retrying with fewer words, so
   "Expo Tel Aviv" resolves to "Tel Aviv"), then calls the **forecast** API for near dates or the **archive** API
   for past dates. Far-future dates degrade gracefully with a friendly message.
3. Parses temperature / precipitation / wind, builds **clothing tips** (with shop links), and stores the result in
   the cache for **5 minutes** via `IMemoryCache.Set(..., TimeSpan.FromMinutes(5))`.

This is exactly the taught pattern (`IHttpClientFactory` + `IMemoryCache`) and it means repeated views of the same
event within 5 minutes make **zero** extra network calls.

---

## 8. Advanced features (four implemented)

1. **Event admin UI** — create / update / delete events from `admin.html`.
2. **Session admin UI** — create / update / delete sessions (adds `PUT` & `DELETE /api/session/{id}`).
3. **Weather-based clothing recommendations** — `WeatherService` maps the forecast to clothing suggestions with
   links to an online store; shown on the event page.
4. **Statistics dashboard** — `stats.html` + `/api/stats`: total events/sessions/users/registrations, average
   participants per session, and events grouped per month (LINQ `GroupBy`).

(See `docs/AdvancedFeatures.*` for the write-up.)

---

## 9. Setup & run

**Prerequisites:** .NET 8 SDK, SQL Server (`.\SQLEXPRESS`).

### Step 1 — create the database
Run `DATABASE/EventSystem.sql` against your SQL Server (SSMS, Azure Data Studio, or
`sqlcmd -S .\SQLEXPRESS -i DATABASE\EventSystem.sql`). It creates the `EventSystem` database, tables and seed data.
If your instance name differs, update the connection string in `WebApi/appsettings.json`.

### Step 2 — run the API
```
dotnet run --project WebApi
```
Opens Swagger at `http://localhost:5234/swagger`. Serilog writes to the console and to `WebApi/logs/log-<date>.txt`.

### Step 3 — run the client
In a second terminal:
```
dotnet run --project Client
```
Open `http://localhost:5013`. (Run both projects together; CORS is already open for the client origin.)

> Verified working: the solution builds with **0 warnings / 0 errors**, and all endpoints + business rules were
> exercised against the live database (see the smoke-test results below).

### Smoke-test results (live)
- `GET /event/schedule` → 200, both events sorted by date.
- `GET /user` → 200, all 5 users.
- Duplicate registration → **400** "User 'John Doe' is already registered to session …".
- Overlapping registration → **400** naming both sessions.
- Out-of-range session → **400** "Session times must be within the event date range …".
- `GET /event/2/weather` → 200, real forecast (Max 31.7 °C) + clothing tips; second call served from cache.

---

## 10. Testing with Postman
Import `EventSystem.postman_collection.json`. It is organised into **Events / Sessions / Users / Statistics /
Edge cases**. The *Edge cases* folder contains the required **valid scenario** (a successful registration) and the
**edge cases** that return 400 (duplicate, overlap, out-of-range). Set the `baseUrl` variable if your port differs.

---

## 11. Deliverables checklist
- [x] Solution with **3 projects**: `DATA`, `WebApi`, `Client`.
- [x] Updated **`DATABASE/EventSystem.sql`** (schema + 5 users).
- [x] **Postman collection** with valid + edge-case requests.
- [x] **Advanced-features documentation** (`docs/`).
- [x] **GitHub** repository + `GitHubLink.txt`.
- [x] This **README**.

---

## 12. Defense cheat-sheet (likely questions)

- **"Show me the three layers."** Controllers in `WebApi/Controllers`, business logic in `WebApi/Services`, data
  access in `DATA/Repositories`. They talk only through interfaces, wired in `Program.cs`.
- **"Where is the overlap logic?"** `SessionService.RegisterUserAsync` — the `requestedStart < existingEnd &&
  requestedEnd > existingStart` check over the user's registered sessions.
- **"How do you prevent duplicate registration?"** Service check (`IsUserRegisteredAsync`) **and** the composite
  primary key `(SessionId, UserId)` in the DB.
- **"Why DTOs?"** To avoid exposing EF entities, to shape exactly what the client needs, and to decouple the API
  contract from the database model. Mapping is done by hand in the services.
- **"How does caching work / why?"** `IMemoryCache` keyed by `location|date`, 5-minute expiry, to avoid repeated
  Open-Meteo calls and speed up the server.
- **"What happens when you delete an event?"** Its sessions and their registrations are removed automatically via
  the `ON DELETE CASCADE` foreign keys.
- **"Database-First vs Code-First?"** Database-First: the SQL schema is the source of truth; the entities +
  `DbContext` were generated with `dotnet ef dbcontext scaffold`.
- **"Where are errors handled?"** Every controller action wraps the service call in `try/catch`, logs via Serilog,
  and returns `BadRequest(ex.Message)` (400) or `NotFound` (404).
