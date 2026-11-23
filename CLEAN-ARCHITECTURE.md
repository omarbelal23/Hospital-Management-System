# Clean Architecture

The backend is split into four projects with dependencies pointing inward:

```text
Hospital.API  ───────► Hospital.Application ◄─────── Hospital.Infrastructure
                              │                              │
                              ▼                              ▼
                       Hospital.Domain ◄─────────────────────┘
```

## Project responsibilities

- **Hospital.Domain** contains entities and core relationships. It has no project or framework dependencies.
- **Hospital.Application** contains DTOs, validation, use cases, business rules, and repository/service abstractions. It references Domain only.
- **Hospital.Infrastructure** implements repository contracts with EF Core, configures the DbContext, and provides password hashing and JWT token creation. It references Application and Domain.
- **Hospital.API** contains HTTP controllers, authentication and authorization setup, exception handling, and EF migrations. Controllers call Application services and do not query EF Core directly. It references Application and Infrastructure.
- **Hospital.Client** remains the React application and calls the API through its client-side service modules.

## Dependency injection

`Hospital.API/Program.cs` composes the application and infrastructure layers through `AddApplication()` and `AddInfrastructure(configuration)`. Infrastructure points EF Core to the configured `DefaultConnection` and keeps migrations in the API assembly.

## Rules for future changes

1. Put business rules in Application services; keep controllers as HTTP adapters.
2. Put interfaces used by use cases in Application and implementations in Infrastructure.
3. Keep EF Core, SQL Server, and other persistence details out of Domain and Application.
4. Put shared business entities in Domain and transport/request/response models in Application DTOs.
5. Preserve API routes, DTO contracts, authorization attributes, and migrations when changing internal layer ownership.
