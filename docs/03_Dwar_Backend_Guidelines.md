# Dwar — Backend Guidelines (AI Instructions)

> Audience: any AI assistant or developer writing .NET backend code for Dwar.
> Stack: **.NET 8, ASP.NET Core Web API, EF Core (Npgsql), PostgreSQL, Microservices architecture.**

---

## 1. Architecture Overview
- **Microservices**: each business capability is its own deployable ASP.NET Core Web API project with its own database/schema (see DB guidelines).
- **API Gateway**: a single entry point (YARP or Ocelot) routes `/api/{service}/...` to the correct microservice. Clients (React admin panel, Android, iOS) only ever talk to the gateway.
- **Initial services** (build in this order — see Roadmap doc):
  1. `Dwar.Identity.Api` — auth, users, roles, permissions
  2. `Dwar.MasterData.Api` — lookup types/values, departments, and every other dropdown-source entity, **plus the generic Dropdown API**
  3. `Dwar.Gateway` — API gateway routing to the above
  4. Additional business services added one at a time as the roadmap progresses

Services communicate with each other only via HTTP APIs (or later, a message broker for async events) — never via direct database access across service boundaries.

---

## 2. Folder Structure — Functionality-Based (not layer-based at the top level)
Inside each microservice, organize by **feature/module first**, technical layer second. Never dump everything into generic `Controllers/`, `Services/`, `Models/` folders at the project root.

```
Dwar.MasterData.Api/
 ├── Modules/
 │    ├── Dropdowns/
 │    │    ├── Controllers/
 │    │    │    └── DropdownsController.cs
 │    │    ├── Services/
 │    │    │    ├── IDropdownProvider.cs
 │    │    │    ├── DropdownProviderRegistry.cs
 │    │    │    └── Providers/
 │    │    │         ├── LookupDropdownProvider.cs
 │    │    │         └── DepartmentDropdownProvider.cs
 │    │    └── Dtos/
 │    │         ├── DropdownItemDto.cs
 │    │         └── DropdownQueryDto.cs
 │    │
 │    ├── LookupManagement/
 │    │    ├── Controllers/LookupTypesController.cs
 │    │    ├── Controllers/LookupValuesController.cs
 │    │    ├── Services/ILookupTypeService.cs / LookupTypeService.cs
 │    │    ├── Repositories/ILookupTypeRepository.cs / LookupTypeRepository.cs
 │    │    ├── Entities/LookupType.cs / LookupValue.cs
 │    │    └── Dtos/LookupTypeDto.cs / LookupValueDto.cs
 │    │
 │    └── Departments/
 │         ├── Controllers/DepartmentsController.cs
 │         ├── Services/IDepartmentService.cs / DepartmentService.cs
 │         ├── Repositories/IDepartmentRepository.cs / DepartmentRepository.cs
 │         ├── Entities/Department.cs
 │         └── Dtos/DepartmentDto.cs
 │
 ├── Common/
 │    ├── ApiResponse.cs
 │    ├── PagedResult.cs
 │    ├── Exceptions/
 │    └── Middleware/
 │
 ├── Infrastructure/
 │    ├── Persistence/
 │    │    ├── MasterDataDbContext.cs
 │    │    └── Migrations/
 │    └── DependencyInjection/
 │         └── ServiceRegistration.cs
 │
 └── Program.cs
```

**Rule**: a new person (or AI) should be able to find everything about "Departments" inside `Modules/Departments/` — controller, service, repository, entity, DTO — without hunting through unrelated folders. Never name a file `Helper.cs`, `Misc.cs`, `Utils1.cs`, `Service.cs` — always name it after the feature it serves (`DepartmentService.cs`, `DropdownProviderRegistry.cs`).

---

## 3. OOP / SOLID Rules
- **Single Responsibility**: one class = one job. A controller only handles HTTP concerns; a service only handles business logic; a repository only handles data access.
- **Dependency Inversion**: controllers depend on service **interfaces** (`IDepartmentService`), services depend on repository **interfaces** (`IDepartmentRepository`). Concrete classes are wired up in DI (`ServiceRegistration.cs`), never `new`'d inside another class.
- **Repository + Unit of Work**: each module's repository wraps its own EF Core queries; a shared `IUnitOfWork` coordinates `SaveChangesAsync()` across repositories within a request.
- **Strategy Pattern** for the generic dropdown mechanism (see §4) — this is the concrete OOP payoff of this whole architecture.
- **DTOs, not entities**, cross the API boundary. Never return EF Core entities directly from a controller.
- Favor composition and small interfaces over inheritance-heavy hierarchies.

---

## 4. The Generic Dropdown API (core reusable pattern)
Goal: **one endpoint, one frontend component, N dropdown sources** — driven entirely by the database.

### 4.1 Contract
```
GET /api/dropdowns/{key}?search={text}&page={n}&pageSize={n}
```
Response:
```json
{
  "success": true,
  "data": {
    "items": [
      { "value": "b1a2...", "label": "Finance" },
      { "value": "c3d4...", "label": "Human Resources" }
    ],
    "totalCount": 42,
    "page": 1,
    "pageSize": 20
  }
}
```
`{key}` is a stable string identifier such as `departments`, `countries`, `order-status` — never a raw table name from the client, so there is no SQL-injection surface.

### 4.2 Interface (Strategy Pattern)
```csharp
public interface IDropdownProvider
{
    Task<PagedResult<DropdownItemDto>> GetItemsAsync(string? search, int page, int pageSize, CancellationToken ct);
}
```

### 4.3 Concrete providers (one per dropdown source, implements the same interface)
```csharp
public class DepartmentDropdownProvider : IDropdownProvider
{
    private readonly IDepartmentRepository _repository;
    public DepartmentDropdownProvider(IDepartmentRepository repository) => _repository = repository;

    public async Task<PagedResult<DropdownItemDto>> GetItemsAsync(
        string? search, int page, int pageSize, CancellationToken ct)
    {
        var (items, total) = await _repository.SearchActiveAsync(search, page, pageSize, ct);
        return new PagedResult<DropdownItemDto>
        {
            Items = items.Select(d => new DropdownItemDto(d.Id.ToString(), d.Name)).ToList(),
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        };
    }
}
```
`LookupDropdownProvider` works the same way but is parameterized by `lookup_type_id`/code internally, so it alone can serve every simple lookup dropdown (status, priority, gender, etc.) from `lookup_types`/`lookup_values`.

### 4.4 Registry (keyed DI, .NET 8 keyed services)
```csharp
// ServiceRegistration.cs
services.AddKeyedScoped<IDropdownProvider, DepartmentDropdownProvider>("departments");
services.AddKeyedScoped<IDropdownProvider, LookupDropdownProvider>("order-status");
services.AddKeyedScoped<IDropdownProvider, LookupDropdownProvider>("gender");
// Adding a new dropdown = one new line here (+ a provider class if it's a new master table)
```

### 4.5 Controller (one controller serves every key — never write a new controller per dropdown)
```csharp
[ApiController]
[Route("api/dropdowns")]
public class DropdownsController : ControllerBase
{
    private readonly IServiceProvider _serviceProvider;
    public DropdownsController(IServiceProvider serviceProvider) => _serviceProvider = serviceProvider;

    [HttpGet("{key}")]
    public async Task<IActionResult> Get(
        string key, [FromQuery] string? search, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        var provider = _serviceProvider.GetKeyedService<IDropdownProvider>(key);
        if (provider is null)
            return NotFound(ApiResponse<object>.Fail($"No dropdown registered for key '{key}'"));

        var result = await provider.GetItemsAsync(search, page, pageSize, ct);
        return Ok(ApiResponse<PagedResult<DropdownItemDto>>.Ok(result));
    }
}
```

**Result**: adding a brand-new dropdown to the whole system (web + Android + iOS) never requires a new endpoint or new UI component — only a DB table (if needed), a provider class, and one registry line.

---

## 5. Standard API Response Envelope
Every endpoint in every service returns the same shape:
```csharp
public class ApiResponse<T>
{
    public bool Success { get; set; }
    public T? Data { get; set; }
    public string? Message { get; set; }
    public List<string>? Errors { get; set; }

    public static ApiResponse<T> Ok(T data, string? message = null) => new() { Success = true, Data = data, Message = message };
    public static ApiResponse<T> Fail(string message, List<string>? errors = null) => new() { Success = false, Message = message, Errors = errors };
}
```

---

## 6. Authentication & Authorization
- JWT issued by `Dwar.Identity.Api`; validated by every downstream service via standard ASP.NET Core JWT bearer middleware.
- Roles/permissions are read from the token claims (populated from the `roles`/`permissions`/`role_permissions` tables at login) — never hardcode role name checks like `if (user.Role == "Admin")`; check permission codes (`[Authorize(Policy = "USERS_CREATE")]`) built dynamically from DB-driven permission codes.

---

## 7. Configuration & Secrets
`appsettings.json` (dummy placeholders — replace with real values, or share the real ones):
```json
{
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5432;Database=dwar_masterdata_db;Username=dwar_user;Password=CHANGE_ME;"
  },
  "Jwt": {
    "Issuer": "Dwar.Identity",
    "Audience": "Dwar.Clients",
    "SigningKey": "CHANGE_ME_LONG_RANDOM_SECRET"
  }
}
```
Never commit real secrets; use `appsettings.Development.json` (gitignored) or environment variables / a secret manager in production.

---

## 8. Testing
- xUnit for unit tests, one test project per microservice, folder structure mirrors `Modules/`.
- Every service class gets tests for its business rules; every dropdown provider gets a test confirming it returns only `is_active = true` rows.

---

## 9. Naming Conventions Summary
| Item | Convention | Example |
|---|---|---|
| Project | `Dwar.<Service>.Api` | `Dwar.MasterData.Api` |
| Module folder | PascalCase, plural feature name | `Departments/`, `Dropdowns/` |
| Controller | `<Feature>Controller` | `DepartmentsController` |
| Service interface/impl | `I<Feature>Service` / `<Feature>Service` | `IDepartmentService` |
| Repository interface/impl | `I<Feature>Repository` / `<Feature>Repository` | `IDepartmentRepository` |
| Entity | Singular noun | `Department` |
| DTO | `<Feature><Purpose>Dto` | `DepartmentCreateDto`, `DepartmentDto` |

No file is ever named generically (`Service.cs`, `Helper.cs`, `Class1.cs`) — every name states the functionality it implements.
