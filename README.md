# TaskNest

Multi-tenant SaaS project management — Jira/Asana tarzı takım iş yönetim uygulaması.

## Teknoloji Yığını

| Katman | Teknoloji |
|---|---|
| Backend | ASP.NET Core 8, EF Core 8, SignalR |
| Database | SQL Server |
| Auth | JWT (access 1h / refresh 14d), BCrypt |
| Background | Hangfire |
| Storage | Azure Blob Storage |
| Email | MailKit |
| Frontend | Angular 18 (ayrı klasör) |

## Proje Yapısı

```
tasknest/
├── src/
│   ├── TaskNest.Api/           # ASP.NET Core 8 Web API (giriş noktası)
│   ├── TaskNest.Application/   # İş mantığı, servisler, DTO'lar
│   ├── TaskNest.Core/          # Domain entity'leri, interface'ler
│   └── TaskNest.Infrastructure/# EF Core, repository'ler, dış servisler
├── tests/
│   └── TaskNest.Tests/         # xUnit unit + integration testler
├── docs/                       # Spec dosyaları
└── TaskNest.sln
```

## Hızlı Başlangıç

```bash
# Gereksinimler: .NET 8 SDK, SQL Server

# User secrets
cd src/TaskNest.Api
dotnet user-secrets set "Jwt:SecretKey" "your-secret-key-min-32-chars"
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.;Database=TaskNest;Trusted_Connection=True;"

# Migration & çalıştırma
dotnet ef migrations add InitialCreate -p src/TaskNest.Infrastructure -s src/TaskNest.Api
dotnet ef database update -p src/TaskNest.Infrastructure -s src/TaskNest.Api
dotnet run --project src/TaskNest.Api
```

## Geliştirme Fazları

- **Phase 1** (Foundation): Auth, JWT, multi-tenancy — ✅ tamamlandı
- **Phase 2** (Core Hierarchy): Workspace, Project, Board, List, Label
- **Phase 3** (Tasks + Real-Time): Task CRUD, SignalR, Comments, Attachments
- **Phase 4** (Notifications + Dashboard): Hangfire jobs, Email, Dashboard
