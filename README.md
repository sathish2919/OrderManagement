# S-Template ASP.NET Core API - DDD Clean Architecture

A .NET 10 or .NET 11 ASP.NET Core API starter with separate Domain, Application, Infrastructure, and API projects. The work-order and technician model demonstrates aggregates, value objects, application use cases, repository abstractions, EF Core persistence, and tests.

## OrderManagement quick start

The repository is ready to build and run without first installing it as a template:

```powershell
dotnet restore OrderManagement.slnx
dotnet build OrderManagement.slnx
dotnet test OrderManagement.TestSuite\OrderManagement.Tests\OrderManagement.Tests.csproj
dotnet run --project OrderManagement\OrderManagement.Api\OrderManagement.Api.csproj --launch-profile https
```

The HTTPS launch profile serves the API on `https://localhost:7010` and `http://localhost:5124`. In Development, OpenAPI is available at `/openapi/v1.json` and Scalar is available at `/scalar/v1`.

The development configuration uses SQL Server LocalDB and the `OrderManagement` database. The API applies pending migrations and seeds example data during the first normal startup. Use `dotnet user-secrets` to override the development connection string if needed.

## API resources

| Resource | Description |
| --- | --- |
| `/api/technicians` | Create, query, update, change status, and delete technicians. |
| `/api/workorders` | Create, query, update, assign or unassign technicians, and delete work orders. |

Common paged query parameters are `Status`, `Priority`, `Search`, `PageNumber`, and `PageSize`. Pagination support varies by resource and `Priority` applies only to work orders.

## Prerequisites

- Git and a .NET SDK for the selected target framework: .NET 10 or .NET 11. The default is .NET 10.
- Visual Studio with .NET development tools, if using the Visual Studio project-creation dialog.
- SQL Server; the default development connection uses Windows SQL Server LocalDB. On other platforms, configure an accessible SQL Server instance.

## Install the template

Clone this repository using its GitHub URL, then install from the folder containing `.template.config`. Replace `<repository-url>` with the URL from GitHub's **Code** button:

```powershell
git clone "<repository-url>" S-Template
cd S-Template
dotnet new install .
dotnet new list ordermanagement-ddd
```

This installs the template on your machine, not a new solution. After updating the checkout, reinstall it with `dotnet new install . --force`. Run `dotnet new uninstall .` from the same checkout to remove it; `dotnet new uninstall` lists installed packages and their uninstall commands.

Existing generated solutions are not renamed when the template is updated. The default development database name can also change between template versions; configure the existing connection explicitly if you need to keep using an existing database.

## Create a solution

From the template checkout, create the generated solution beside it, not inside it. Give each project a distinct database name:

```powershell
dotnet new ordermanagement-ddd --name Contoso.Service --output ..\Contoso.Service --database-name ContosoServiceDb
```

Alternatively, in Visual Studio select **Create a new project**, search for **S-Template ASP.NET Core API - DDD Clean Architecture**, enter the solution name, and choose the available configuration options. If the template does not appear after installation, restart Visual Studio. The CLI generates `Contoso.Service.slnx`; Visual Studio may use the solution name entered in its dialog.

Then build, test, and run it:

```powershell
cd ..\Contoso.Service
dotnet build Contoso.Service.slnx
dotnet test Contoso.Service.TestSuite\Contoso.Service.Tests\Contoso.Service.Tests.csproj
dotnet run --project Contoso.Service\Contoso.Service.Api\Contoso.Service.Api.csproj
```

The template replaces `OrderManagement` in project names, namespaces, and solution references with the supplied name. Before running the API, check the database configuration and initialization notes below.

## Generated solution structure

For `--name Contoso.Service`, the generated files have this structure (selected folders shown):

```text
Contoso.Service/
  Contoso.Service.slnx
  Contoso.Service/
    Contoso.Service.Api/              Controllers, middleware, API configuration
    Contoso.Service.Application/      Use cases, contracts, DTOs, validation
    Contoso.Service.Domain/           Entities, aggregate roots, value objects
    Contoso.Service.Infrastructure/   Persistence, repositories, migrations
  Contoso.Service.TestSuite/
    Contoso.Service.Tests/            API, application, domain and infrastructure tests
```

The solution groups the four production projects under the `Contoso.Service` solution folder and the test project under `Contoso.Service.TestSuite`. Solution folders are a Visual Studio view and are distinct from physical directories. Open the generated `.slnx` with **File > Open > Project/Solution** if necessary. If a previously generated solution is flat, group its existing project entries in `<Folder>` elements or recreate it using the updated template.

For template maintainers: `template-content\OrderManagement.Template.sln` contains solution XML under a `.sln` source name for Visual Studio host compatibility and is generated as `.slnx`. Keep its project and folder entries synchronized with `OrderManagement.slnx`.

### Template options

Run `dotnet new ordermanagement-ddd --help` for the full option list. Common options are:

| Option | Purpose |
| --- | --- |
| `--framework net10.0` or `--framework net11.0` | Select the target framework; .NET 10 is the default. |
| `--database-name MyServiceDb` | Set the development LocalDB database name. |
| `--no-openapi` | Omit OpenAPI and Scalar support. |
| `--no-https` | Omit HTTPS redirection and the HTTPS launch profile. |
| `--use-program-main` | Generate an explicit `Program.Main` instead of top-level statements. |
| `--exclude-launch-settings` | Omit `launchSettings.json`. |

For example:

```powershell
dotnet new ordermanagement-ddd --name Contoso.Service --output ..\Contoso.Service --framework net11.0 --database-name ContosoServiceDb --no-openapi --no-https --use-program-main
```

Generated projects use the existing .NET 10 EF Core and OpenAPI package versions for both targets. Set a distinct database name for each project to avoid sharing a database. Use only letters, numbers, and underscores for this parameter; it is inserted into a JSON connection string and the template engine does not validate it. `--no-https` should be used only for local development or when HTTPS is handled elsewhere. The starter uses controllers; authentication, minimal APIs, container support, and older .NET versions are not selectable options.

## Repository layout

```text
OrderManagement.slnx
OrderManagement/
  OrderManagement.Api/             HTTP controllers, middleware, composition root
  OrderManagement.Application/     Application services, contracts, DTOs, validation
  OrderManagement.Domain/          Entities, aggregate roots, value objects, invariants
  OrderManagement.Infrastructure/  EF Core persistence, repository implementations, migrations
OrderManagement.TestSuite/
  OrderManagement.Tests/           Domain, application, API, and persistence tests
```

## Architecture boundaries

- **Domain** has no project or infrastructure dependencies. Keep business invariants and domain behavior here; do not put EF Core, HTTP, or persistence concerns in this project.
- **Application** depends on Domain. Keep use-case orchestration, application-facing abstractions, validation, and response/request contracts here.
- **Infrastructure** implements Application abstractions and depends on Application and Domain. Keep EF Core configuration, migrations, and external-service adapters here.
- **API** is the composition root. It depends on Application and Infrastructure to wire the application and expose HTTP endpoints. Controllers should remain thin and delegate to application use cases.
- **Tests** cover domain behavior, application use cases, API behavior, and persistence; SQLite is used for persistence tests.

When adding a capability, put invariants on the relevant domain entity/aggregate, expose the use case through an Application abstraction, implement persistence in Infrastructure, and call it from an API endpoint. Avoid adding business rules to controllers or repositories. Keep aggregate boundaries explicit: a repository should load and save an aggregate, and any cross-aggregate consistency requirement should be handled deliberately in an application use case and protected against concurrent updates where necessary.

This is a pragmatic layered DDD starter, not a framework enforcing every tactical DDD pattern. Add domain events, a mediator, additional bounded contexts, or other abstractions only when the domain needs them.

## Configuration and database

The API uses SQL Server via the `ConnectionStrings:DefaultConnection` configuration key. Configure it through User Secrets for local development rather than committing credentials:

```powershell
dotnet user-secrets init --project OrderManagement\OrderManagement.Api\OrderManagement.Api.csproj
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<your SQL Server connection string>" --project OrderManagement\OrderManagement.Api\OrderManagement.Api.csproj
```

To test the configured connection without starting the API, applying migrations, or seeding data, run:

```powershell
dotnet run --project OrderManagement\OrderManagement.Api\OrderManagement.Api.csproj -- --test-connection
```

The command exits successfully only if it can connect to the configured database. The database must already exist; an unavailable server, missing database, or invalid credentials cause a nonzero exit. `dotnet run` uses the project's launch profile (Development by default); for another environment, use the appropriate launch profile or `--no-launch-profile` and set `ASPNETCORE_ENVIRONMENT`.

On the first normal startup for a SQL Server and database, the API applies migrations and seeds example data. After both succeed, it writes a local marker under the API content root in `.database-initialization`. Later starts with the same server and database skip both migration and seed checks. A failed initialization is retried on the next start. The `--test-connection` command does not create the marker.

Later migrations must be applied explicitly, for example after installing the matching `dotnet-ef` tool:

```powershell
dotnet ef database update --project OrderManagement\OrderManagement.Infrastructure\OrderManagement.Infrastructure.csproj --startup-project OrderManagement\OrderManagement.Api\OrderManagement.Api.csproj
```

The marker is local to the API content root, not stored in the database. It must remain writable and persistent across restarts; deleting it, moving the content root, or using a different server/database triggers initialization again. Changing credentials alone does not. Restoring or recreating a database while retaining its marker requires manually applying migrations; delete the corresponding marker only if you also want sample seeding to run again. Concurrent initializations sharing the marker are not queued: a second process fails to start and must be retried. Separate machines or replicas do not coordinate via this marker. For production deployments, use a controlled migration step and shared coordination instead of relying on this local startup mechanism.

## Build and test

Run from the repository root:

```powershell
dotnet build OrderManagement.slnx
dotnet test OrderManagement.TestSuite\OrderManagement.Tests\OrderManagement.Tests.csproj
```

## Local development JWT

The API validates JWTs; it does not expose a login or token-issuing HTTP endpoint. For local testing, use the development-only command below. It runs without starting the API or connecting to the database. Never reuse the development key, issuer, or audience for production; anyone with the key can create tokens. Use a trusted identity provider and appropriate authorization policies in production.

From the repository root, initialize user secrets if you have not already done so, and create a random signing key:

```powershell
dotnet user-secrets init --project OrderManagement\OrderManagement.Api\OrderManagement.Api.csproj
$bytes = New-Object byte[] 32
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
dotnet user-secrets set "JwtSettings:SecretKey" ([Convert]::ToBase64String($bytes)) --project OrderManagement\OrderManagement.Api\OrderManagement.Api.csproj
```

The development configuration supplies the issuer and audience. `JwtSettings:TokenLifetimeInMinutes` controls the lifetime (1-1440 minutes; default 60). The signing key in user secrets overrides the placeholder in development configuration. Start or restart the API with the `https` launch profile, then run this in another terminal:

```powershell
dotnet run --project OrderManagement\OrderManagement.Api\OrderManagement.Api.csproj --launch-profile https -- --create-dev-token
```

Copy the resulting JWT into your API client's Bearer Token field, or send `Authorization: Bearer <token>` with the technician DELETE request. Treat the token like a password; do not commit or share it. The command only works when the environment is Development. Missing, invalid, or expired tokens receive HTTP 401.

## API endpoint reference

### Technicians

| Method | Endpoint | Description |
| --- | --- | --- |
| `GET` | `/api/technicians` | Get all technicians. |
| `GET` | `/api/technicians/paged` | Get technicians using status, search, and pagination parameters. |
| `GET` | `/api/technicians/{id}` | Get a technician by ID. |
| `POST` | `/api/technicians` | Create a technician. |
| `PUT` | `/api/technicians/{id}` | Update a technician. |
| `PATCH` | `/api/technicians/{id}/status` | Change a technician status. |
| `DELETE` | `/api/technicians/{id}` | Delete a technician; requires a valid JWT bearer token. |

The API validates tokens using `JwtSettings:ValidIssuer`, `JwtSettings:ValidAudience`, and `JwtSettings:SecretKey`. Configure a sufficiently strong signing key through user secrets or a secure configuration provider, rather than committing it. For HS256, use a key of at least 32 bytes. Send a token issued with the matching issuer, audience, and signing key in the `Authorization: Bearer <token>` header. This API does not provide a token-issuing endpoint. Missing or invalid tokens receive HTTP 401.

Technician status values: `Available`, `Busy`, and `Inactive`.

Example create request:

```json
{
  "fullName": "Alex Morgan",
  "email": "alex.morgan@example.com",
  "specialty": "Electrical"
}
```

### Work orders

| Method | Endpoint | Description |
| --- | --- | --- |
| `GET` | `/api/workorders` | Get all work orders. |
| `GET` | `/api/workorders/paged` | Get work orders using status, priority, search, and pagination parameters. |
| `GET` | `/api/workorders/{id}` | Get a work order by ID. |
| `POST` | `/api/workorders` | Create a work order. |
| `PUT` | `/api/workorders/{id}` | Update a work order. |
| `POST` | `/api/workorders/{id}/assign` | Assign a technician. |
| `POST` | `/api/workorders/{id}/unassign` | Unassign the current technician. |
| `DELETE` | `/api/workorders/{id}` | Delete a work order. |

Work-order status values: `Open`, `InProgress`, `Completed`, and `Cancelled`. Priority values: `Low`, `Medium`, `High`, and `Critical`.

Example create request:

```json
{
  "title": "Replace damaged outlet",
  "description": "Replace the outlet in conference room 3.",
  "priority": "High",
  "technicianId": null
}
```
