# Schedule API

REST API to manage tasks, reminders, goals and rewards, with user accounts and role-based access.
Built with C# and ASP.NET Core as a project for my software development degree.

## Tech stack

- .NET 8, ASP.NET Core Web API
- Entity Framework Core and SQL Server
- ASP.NET Core Identity and JWT authentication
- AutoMapper and Swagger
- xUnit, with SQLite in memory for integration tests

## Project structure

| Project | Responsibility |
|---|---|
| `WebApi` | Controllers, mapping profiles, migrations and startup |
| `Application` | Application layer and DTOs |
| `Repository` | Generic repository |
| `DataAccess` | EF Core context and Identity configuration |
| `Entities` | Domain entities |
| `Abstractions` | Interfaces shared between layers |
| `Services` | JWT generation |
| `Tests` | Unit and integration tests |

## Getting started

You need the .NET 8 SDK (or later), the .NET 8 runtime, and SQL Server or LocalDB.

1. Clone the repository:

   ```bash
   git clone https://github.com/fakusu/ScheduleAPIGiannone.git
   cd ScheduleAPIGiannone
   ```

2. Set the key used to sign the tokens. It must have at least 64 characters and is stored outside the repository:

   ```bash
   dotnet user-secrets set "JwtConfig:Secret" "<a random string of 64 or more characters>" --project WebApi
   ```

3. The default connection uses LocalDB. To use another SQL Server:

   ```bash
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<your connection string>" --project WebApi
   ```

4. Set the first administrator. The account is created on startup if there is no administrator yet. The password needs at least 6 characters, with uppercase, lowercase, a number and a symbol:

   ```bash
   dotnet user-secrets set "AdminInicial:Email" "<email>" --project WebApi
   dotnet user-secrets set "AdminInicial:Password" "<password>" --project WebApi
   ```

5. Create the database and run the API:

   ```bash
   dotnet tool install --global dotnet-ef --version 9.0.6
   dotnet ef database update --project WebApi
   dotnet run --project WebApi --launch-profile http
   ```

6. Open http://localhost:5148/swagger.

## Authentication

1. Create a user with `POST /api/Auth/Register`.
2. Log in with `POST /api/Auth/login` to get a token, valid for 4 hours.
3. In Swagger, select **Authorize** and paste the token.

Only an `Administrador` can manage roles and assign them to users.
For tasks, the `Cliente` role can read and the `Administrador` role can also create, edit and delete.
For goals, each `Cliente` can only see and change their own, and an `Administrador` can access all of them.

## Tests

```bash
dotnet test
```

The tests do not need SQL Server. They cover token generation, registration, login, role management, the first administrator, goal ownership, editing on every resource, and the permissions and main operations of the tasks and reminders endpoints.
