# LogiTrack API (Final Capstone)

## Architecture Summary

- API: ASP.NET Core controllers in `LogiTrack/Controllers`
- Data: EF Core + SQLite via `LogiTrack/Data/LogiTrackContext.cs`
- Identity: ASP.NET Identity (`ApplicationUser`) + JWT auth
- Authorization: authenticated reads, `Manager`-only writes/deletes
- Performance: inventory list in-memory cache (30s) + query projection + no-tracking reads

## Key Decisions

- Persistence strategy: database-first (`logitrack.db`) verified across server restarts
- Security hardening: self-registration limited to `User` role; manager role seeded at startup
- Validation: DTO data annotations + `[ApiController]` model-state handling
- Temporary order continuity: optional `SessionId` persisted on `Order`

## Main Files

- `LogiTrack/Program.cs`
- `LogiTrack/Data/LogiTrackContext.cs`
- `LogiTrack/Controllers/AuthController.cs`
- `LogiTrack/Controllers/InventoryController.cs`
- `LogiTrack/Controllers/OrderController.cs`
- `LogiTrack/Models/ApplicationUser.cs`
- `LogiTrack/Models/InventoryItem.cs`
- `LogiTrack/Models/Order.cs`
- `LogiTrack/DTOs/*`
- `LogiTrack/Migrations/*`
- `LogiTrack/LogiTrack.http`

## API Routes

- `POST /api/auth/register`
- `POST /api/auth/login`
- `GET /api/inventory`
- `GET /api/inventory/{id}`
- `POST /api/inventory`
- `DELETE /api/inventory/{id}`
- `GET /api/orders`
- `GET /api/orders/{id}`
- `POST /api/orders`
- `DELETE /api/orders/{id}`

Access policy:

- Authenticated users: all `GET` routes
- `Manager` role: all `POST` and `DELETE` routes

## Performance Notes

- `GET /api/inventory` cache key `inventory:list`, TTL 30s
- Cache invalidation on inventory `POST` and `DELETE`
- Timing headers on inventory: `X-Cache`, `X-Elapsed-Ms`
- Timing headers on order reads: `X-Elapsed-Ms`, `X-Query-Mode`

## Quick Start

```bash
dotnet build LogiTrack/LogiTrack.csproj
dotnet ef database update --project LogiTrack/LogiTrack.csproj --startup-project LogiTrack/LogiTrack.csproj
dotnet run --project LogiTrack/LogiTrack.csproj
```

## Workflow Testing

Use `LogiTrack/LogiTrack.http` to run end-to-end scenarios:

- register/login
- role-restricted route checks
- invalid input checks
- cache hit/miss behavior
- inventory/order lifecycle operations
- restart persistence verification for the SQLite database

## Peer Review Submission Notes

- Persistent state verified with SQLite surviving restarts
- Security and role-based access verified through token-based tests
- Performance improvements measured via response timing headers
- Final code organized with DTOs and reduced redundant logic

