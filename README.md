# GamingAPI — Esports Teams, Players & Match Results Tracker

An ASP.NET Core MVC web application for managing esports teams, their rosters, and match results, with automatic team statistics and a ranking table. The project is built around a layered architecture and a two-level automated test suite: **xUnit + Moq** unit tests for business logic and **NUnit + Selenium WebDriver** end-to-end UI tests.

---

## Features

| # | Feature | What it does |
|---|---------|--------------|
| 1 | **Roster management** | Add and remove players on a team. Enforces roster size limits, nickname length (3–20) and uniqueness (case-insensitive), and age range (16–45). |
| 2 | **Player transfers** | Move a player between teams, with checks that the target team exists and has a free slot. |
| 3 | **Match registration** | Record a match between two different teams. Validates the score range (0–99), rejects future dates, and requires both rosters to meet the minimum size. |
| 4 | **Team statistics** | Wins, draws, losses, points (3/1/0), win rate, goals scored/conceded and current win streak, calculated on the fly. |
| 5 | **Team ranking** | Sort the team list by wins, then by win rate. |

Plus full CRUD for teams and match results, soft delete for teams (`IsDeleted` flag with a global EF Core query filter), and cascading removal of a team's players when the team is deleted.

All business rules are enforced on the **server side**, not only in HTML form attributes, so invalid requests are rejected even when the browser is bypassed. User-facing errors are shown in a banner at the top of the page.

## Domain model

```
Team 1 ──── N Player
Team 1 ──── N MatchResult   (a match references two teams: TeamOneId and TeamTwoId)
```

| Entity | Key fields |
|--------|------------|
| `Team` | `Id`, `Name` (unique, trimmed, case-insensitive), `CreatedAt`, `IsDeleted` |
| `Player` | `Id`, `Nickname` (unique), `Age`, `TeamId` |
| `MatchResult` | `Id`, `TeamOneId`, `TeamTwoId`, `TeamOneScore`, `TeamTwoScore`, `PlayedAt` |

Foreign keys use `DeleteBehavior.Restrict`, which is why teams are soft-deleted.

## Architecture

The request flows through four layers:

```
Controller  →  Service  →  Repository  →  DbContext (EF Core)
```

- **Controllers** (`TeamController`, `PlayerController`, `MatchResultController`) handle HTTP, redirects and error messages (via `TempData`).
- **Services** (`TeamService`, `PlayerService`, `MatchResultService`) hold all business rules and validation. They depend only on repository interfaces.
- **Repositories** (`IRepository<T>` / `Repository<T>`) are a generic data-access abstraction.
- **Data** (`DbContextAPI`) contains the EF Core mapping, relationships and the soft-delete query filter.

Dependencies are wired through ASP.NET Core dependency injection. Because services depend on `IRepository<T>`, they can be tested in isolation with mocks.

## Tech stack

- **C# / .NET 9**, ASP.NET Core MVC (Razor views)
- **Entity Framework Core** with **PostgreSQL** (Npgsql) for data access
- **xUnit** and **Moq** for unit tests
- **NUnit** and **Selenium WebDriver** (Chrome) for UI tests

## Getting started

### Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download)
- [PostgreSQL](https://www.postgresql.org/download/) (a running local server or a hosted instance)
- Google Chrome (only for the UI tests)

### Run the application

```bash
git clone https://github.com/Vadym-Hryhorash/GamingAPI-Coursework.git
cd GamingAPI-Coursework
```

1. Set your PostgreSQL connection string in `Coursework-GamingAPI/appsettings.json`, for example:

   ```json
   "ConnectionStrings": {
     "DefaultConnection": "Host=localhost;Port=5432;Database=gaming;Username=postgres;Password=your_password"
   }
   ```

2. Apply the migrations to create the database:

   ```bash
   dotnet ef database update --project Coursework-GamingAPI
   ```

3. Run the app:

   ```bash
   dotnet run --project Coursework-GamingAPI
   ```

Then open the URL printed in the console (for example `http://localhost:5000`) and go to **Teams** to create your first team.

## Testing

The suite has **30 unit-test methods (38 test cases with parameterized data)** and **11 UI tests**.

### Unit tests (xUnit + Moq)

```bash
dotnet test GamingAPI.Tests
```

- Services are tested in isolation: repositories are replaced with `Moq` mocks or in-memory test doubles.
- Every test follows **Arrange–Act–Assert**.
- Every business rule has at least one positive and one negative test; numeric limits additionally have **boundary-value tests** (for example age 15 / 16 / 45 / 46, score -1 / 0 / 99 / 100) written with `[Theory]` and `[InlineData]`.
- Interaction checks use `Verify`, `Times.Once`, `Times.Never` and `It.Is<T>(...)` to confirm that invalid input is never persisted.

### UI tests (NUnit + Selenium)

The UI tests drive a real Chrome browser against a running instance of the app, so **start the application first**, then set `HomeUrl` in `UITests.cs` to the address it listens on, and run:

```bash
dotnet test GamingAPI.UITests
```

- 7 basic scenarios (create / edit / delete a team, add a player, validation error messages) and 4 end-to-end scenarios (roster limit and re-adding a player, transferring a player there and back, a match updating both teams' statistics, ranking by wins).
- All waits are explicit (`WebDriverWait`); there is no `Thread.Sleep`.
- Each test creates its own uniquely named data and cleans it up in `[TearDown]`, so tests are independent and can run in any order.

## Project structure

```
GamingAPI-Coursework/
├── Coursework-GamingAPI/        ASP.NET Core MVC web application
│   ├── Controllers/             Team, Player and MatchResult controllers
│   ├── Data/
│   │   ├── Models/              Team, Player, MatchResult, view models
│   │   └── DbContextAPI.cs      EF Core context, mapping, soft-delete filter
│   ├── Migrations/              EF Core migrations (PostgreSQL)
│   ├── Repositories/            IRepository<T> and Repository<T>
│   ├── Services/                Business logic and validation
│   ├── Views/                   Razor views (Team, MatchResult, Shared)
│   ├── wwwroot/                 Static files
│   └── Program.cs               Startup and dependency injection
├── GamingAPI.Tests/             xUnit + Moq unit tests
└── GamingAPI.UITests/           NUnit + Selenium UI tests
```

## What this project demonstrates

- Separating business logic from the web layer so it can be tested without a database or a browser
- Designing tests with equivalence partitioning and boundary-value analysis
- Server-side validation as the source of truth for business rules
- Soft delete with EF Core global query filters
- A test pyramid: many fast unit tests plus a smaller set of end-to-end UI tests

