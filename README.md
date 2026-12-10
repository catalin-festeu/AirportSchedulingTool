# AirportSchedulingTool


### Project overview

AirportSchedulingTool is a .NET 10 API for managing airlines, aircraft, flights, schedules, and bookings. It's meant to resemble on a smaller scale a system that would be used at an airport level for planning flights, with very simplified rules.
It uses PostgreSQL with EF Core for persisting data.

*AI usage disclosure*: I have used OpenAI Codex when working on the application within a pair-programming paradigm. I was the main code writer, while using AI to plan, validate, search information and review, mainly through a dedicated skill that was routing the searches to certain authoritative resources for best practices and useful working patterns with .NET. A more heavy usage was done on Integration Test where there was a lot of boilerplate to create the tests for the DB, although it would require more simplification and refactoring. The seed.sql script was entirely generated (as it's not critical to the application). 


### Features and Business Rules
The API supports creating and retrieving airlines, aircraft, flights, schedules, and bookings. Airlines and aircraft can also be listed. Schedules can be searched by route and departure date, updated, or deleted.

Schedule assignments enforce a 30-minute turnaround between non-canceled flights. Schedule creation and updates use serializable transactions and row-version checks to detect concurrent changes on the same schedule. Bookings reserve seats on schedules that have not departed or been canceled. Schedules with bookings cannot be deleted in the current version of the application.
The application also guards against concurrent bookings on a single remaining seat of a schedule.


### Architecture
The solution is split into four projects:
- **API** — ASP.NET Core controllers, request types, HTTP error mapping, and application startup. Routes are grouped under /api/airlines, /api/aircraft, /api/flights, /api/schedules, and /api/bookings.
- **Application** — services implement the use cases; commands and queries define inputs; validators check requests; repositories and unit-of-work interfaces keep the services independent of EF Core.
- **Domain** — entities and value objects hold core rules, including airport and airline codes, flight numbers, tail numbers, schedule state, and seat inventory.
- **Infrastructure** — EF Core context and mappings, PostgreSQL repositories, migrations, transaction handling, and translation of database constraint failures into application exceptions.

A typical write follows: controller → application service → domain entity and repository interfaces → EF Core repository → UnitOfWork.SaveChangesAsync. The API returns success responses or maps application Result errors to ProblemDetails.


### Observability

Use this command to follow the API’s console logs.

```bash
docker compose logs -f airport-tool-api
```

Serilog also writes rolling files to a Docker volume that survives container recreation. With the stack running, use this command to copy the files to a local `logs` directory.

```bash
docker compose cp airport-tool-api:/logs/. ./logs
```

### Tests
Unit tests cover domain rules and application services. Integration tests use Testcontainers to start PostgreSQL 18, create an isolated database for each test, and apply the EF Core migrations. The fixture removes the container after the suite.

With the .NET 10 SDK installed and Docker running, run the integration tests from the repository root. The fixture supplies the connection settings.

```bash
dotnet test tests/AirportSchedulingTool.IntegrationTests
```

### How to run locally

Start Docker Desktop(or anything else that would give you access to Docker, like Rancher Desktop; ideally on Windows, the containers should be run on WSL mode, as we run a bash script during startup) and create a `.env` file in the repository root with these local PostgreSQL settings. Please, let me know if it's not working properly.

```dotenv
POSTGRES_DB=airport
POSTGRES_USER=airport
POSTGRES_PASSWORD=change-me-locally
```

From the repository root, build and start the application.

```bash
docker compose up --build
```

Compose starts PostgreSQL and applies the EF Core migrations. On an empty database, it then runs [`seed.sql`](seed.sql) to create 150 demo records, including 100 flight schedules and 10 bookings. The API starts after initialization succeeds. Later starts reuse the data in the PostgreSQL volume.

Open [Swagger UI](http://localhost:8080/swagger/index.html) to browse and try the API.
