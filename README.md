# payWhen 💸

> Split bills with friends. Settle up simply.

A full-stack bill splitting web app built with .NET 10. One shared codebase powers a REST API, a Blazor WebAssembly frontend, and a .NET MAUI mobile app (in progress).

---

## What it does

- Create groups for trips, flatmates, dinners — anything
- Log expenses and split them equally, by percentage, or custom amounts
- See who owes what across the whole group
- Get a simplified settlement plan — minimum transactions to clear all debts
- Invite friends by email

---

## Tech stack

| Layer | Technology |
|---|---|
| Backend API | ASP.NET Core 10 Web API |
| Frontend | Blazor WebAssembly |
| Mobile | .NET MAUI (iOS + Android) |
| Shared logic | .NET Class Library |
| Database | PostgreSQL via Entity Framework Core |
| Auth | JWT Bearer tokens |
| UI components | MudBlazor |
| Password hashing | BCrypt.Net |
| API docs | Swagger (Swashbuckle) |

---

## Project structure

```
payWhen/
├── payWhen.sln
└── src/
    ├── payWhen.Shared/          # Models, DTOs, split calculator — shared by all projects
    │   ├── Models/
    │   │   ├── User.cs
    │   │   ├── Group.cs
    │   │   ├── Expense.cs
    │   │   └── ExpenseSplit.cs
    │   ├── DTOs/
    │   │   ├── AuthDto.cs
    │   │   ├── GroupDto.cs
    │   │   ├── ExpenseDto.cs
    │   │   └── SettlementDto.cs
    │   └── Services/
    │       └── SplitCalculator.cs
    │
    ├── payWhen.API/             # ASP.NET Core REST API
    │   ├── Controllers/
    │   │   ├── AuthController.cs
    │   │   ├── GroupsController.cs
    │   │   └── ExpensesController.cs
    │   ├── Data/
    │   │   └── AppDbContext.cs
    │   ├── Services/
    │   │   └── TokenService.cs
    │   └── Program.cs
    │
    ├── payWhen.Web/             # Blazor WebAssembly frontend
    │   ├── Pages/
    │   │   ├── Login.razor
    │   │   ├── Dashboard.razor
    │   │   └── GroupDetail.razor
    │   ├── Dialogs/
    │   │   ├── CreateGroupDialog.razor
    │   │   └── AddExpenseDialog.razor
    │   ├── Services/
    │   │   ├── AuthService.cs
    │   │   ├── GroupService.cs
    │   │   └── ExpenseService.cs
    │   └── Program.cs
    │
    └── payWhen.Mobile/          # .NET MAUI — iOS + Android (in progress)
```

---

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [PostgreSQL](https://www.postgresql.org/download/) — or Docker
- [dotnet-ef CLI tool](https://learn.microsoft.com/en-us/ef/core/cli/dotnet)

---

## Getting started

### 1. Clone the repo

```bash
git clone https://github.com/yourusername/payWhen.git
cd payWhen
```

### 2. Start PostgreSQL

The easiest way — Docker:

```bash
docker run --name paywhen-db \
  -e POSTGRES_PASSWORD=yourpassword \
  -e POSTGRES_DB=paywhen \
  -p 5432:5432 \
  -d postgres
```

Or use a local PostgreSQL installation.

### 3. Configure the API

Open `src/payWhen.API/appsettings.json` and update:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=paywhen;Username=postgres;Password=yourpassword"
  },
  "Jwt": {
    "Key": "your-secret-key-minimum-32-characters-long",
    "Issuer": "payWhen.API",
    "Audience": "payWhen.Clients"
  }
}
```

### 4. Install the EF Core CLI tool

```bash
dotnet tool install --global dotnet-ef
export PATH="$PATH:$HOME/.dotnet/tools"   # add to ~/.zprofile to make permanent
```

### 5. Run database migrations

```bash
dotnet ef migrations add InitialCreate --project src/payWhen.API
dotnet ef database update --project src/payWhen.API
```

### 6. Start the API

```bash
dotnet run --project src/payWhen.API
```

API runs at `http://localhost:5129`
Swagger UI at `http://localhost:5129/swagger`

### 7. Start the web app

Open a second terminal:

```bash
dotnet run --project src/payWhen.Web
```

Web app runs at `http://localhost:5192` (port may vary — check terminal output).

> Make sure the port matches the CORS configuration in `src/payWhen.API/Program.cs`

---

## API endpoints

### Auth

| Method | Endpoint | Description | Auth required |
|---|---|---|---|
| POST | `/api/auth/register` | Create account | No |
| POST | `/api/auth/login` | Login, returns JWT | No |

### Groups

| Method | Endpoint | Description | Auth required |
|---|---|---|---|
| GET | `/api/groups` | List my groups | Yes |
| POST | `/api/groups` | Create a group | Yes |
| POST | `/api/groups/{id}/members` | Add member by email | Yes (admin) |
| GET | `/api/groups/{id}/balances` | Get balances for group | Yes |
| GET | `/api/groups/{id}/settle` | Get settlement plan | Yes |

### Expenses

| Method | Endpoint | Description | Auth required |
|---|---|---|---|
| GET | `/api/expenses?groupId={id}` | List expenses for group | Yes |
| POST | `/api/expenses` | Log a new expense | Yes |
| PATCH | `/api/expenses/splits/{id}/settle` | Mark split as settled | Yes |

---

## How split types work

### Equal split
Divides the total evenly among all group members.

```json
{
  "title": "Dinner",
  "amount": 120.00,
  "groupId": "...",
  "splitType": 0,
  "customSplits": []
}
```

### Custom split
You specify each person's exact amount.

```json
{
  "title": "Hotel",
  "amount": 300.00,
  "groupId": "...",
  "splitType": 2,
  "customSplits": [
    { "userId": "...", "amount": 100.00 },
    { "userId": "...", "amount": 200.00 }
  ]
}
```

### Percentage split
Each person's share as a percentage — must sum to 100.

```json
{
  "title": "Groceries",
  "amount": 90.00,
  "groupId": "...",
  "splitType": 1,
  "customSplits": [
    { "userId": "...", "percentage": 33.33 },
    { "userId": "...", "percentage": 66.67 }
  ]
}
```

---

## How debt simplification works

After many expenses, you can end up with a complex web of debts. For example:

```
A owes B $10
B owes C $10
C owes A $5
```

Naive approach: 3 transactions.

payWhen computes each person's **net balance** first:
- Positive = owed money (creditor)
- Negative = owes money (debtor)

Then greedily matches debtors to creditors. Result:

```
A pays C $5   ← 1 transaction. Done.
```

The algorithm lives in `payWhen.Shared/Services/SplitCalculator.cs` — written once, used by API, web, and mobile.

---

## Authentication flow

1. Register or login → API returns a JWT token
2. Blazor stores the token in `localStorage`
3. Every subsequent API call includes `Authorization: Bearer <token>`
4. Token expires after 7 days — user logs in again

---

## Running Swagger

1. Start the API
2. Visit `http://localhost:5129/swagger`
3. Click **Authorize** (lock icon top right)
4. Enter `Bearer <your-token>` after logging in via `/api/auth/login`
5. All authenticated endpoints are now unlocked

---

## Common issues

### Port already in use
```bash
lsof -i :5129      # find what's using the port
kill -9 <PID>      # kill it
```

### CORS error in browser
Add your Blazor app's port to the CORS policy in `src/payWhen.API/Program.cs`:

```csharp
policy.WithOrigins("http://localhost:YOUR_PORT")
```

### dotnet-ef not found
```bash
export PATH="$PATH:$HOME/.dotnet/tools"
```

Add to `~/.zprofile` to make permanent.

### MAUI template not found
```bash
dotnet workload install maui
dotnet workload repair
```

---

## Roadmap

- [x] User auth (register, login, JWT)
- [x] Groups (create, invite members)
- [x] Expenses (equal, percentage, custom splits)
- [x] Balances (net balance per member)
- [x] Debt simplification algorithm
- [x] Blazor web UI
- [ ] .NET MAUI mobile app
- [ ] Mark settlements as paid
- [ ] Push notifications
- [ ] Receipt scanning (camera)
- [ ] Docker + Docker Compose
- [ ] CI/CD with GitHub Actions
- [ ] Deploy to Azure

---

## .NET concepts covered

Building payWhen touches the following .NET concepts:

- **C# fundamentals** — classes, records, enums, generics, nullable reference types
- **LINQ** — filtering, projecting, aggregating collections
- **Async/await** — non-blocking API calls throughout
- **Entity Framework Core** — code-first models, migrations, relationships, eager loading
- **Dependency injection** — constructor injection, scoped/transient/singleton lifetimes
- **ASP.NET Core** — controllers, routing, middleware pipeline, model binding
- **JWT auth** — token generation, validation, claims
- **Blazor WebAssembly** — components, pages, two-way binding, dialogs, JavaScript interop
- **Shared libraries** — write once, use in API + web + mobile

---

## License

MIT