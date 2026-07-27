# Developer Onboarding Guide

**ETOP — Enterprise Telecom Observability Platform**
**Version:** 0.7.1

---

## 1. Prerequisites

### Required Software

| Software | Version | Purpose |
|----------|---------|---------|
| .NET SDK | 8.0+ | Backend development |
| Node.js | 18+ | Frontend development |
| npm | 9+ | Package management |
| PostgreSQL | 16+ | Database |
| Redis | 7+ | Caching |
| Git | 2.x | Version control |
| Docker | 24+ | Containerization (optional) |

### Recommended Tools

| Tool | Purpose |
|------|---------|
| Visual Studio 2022 | IDE |
| VS Code | Frontend development |
| pgAdmin | Database management |
| Postman | API testing |

---

## 2. Environment Setup

### Step 1: Clone Repository

```bash
git clone https://github.com/your-org/etop.git
cd etop
```

### Step 2: Install .NET Dependencies

```bash
dotnet restore
```

### Step 3: Install Frontend Dependencies

```bash
cd client
npm install
cd ..
```

### Step 4: Setup Database

#### Option A: Docker (Recommended)

```bash
docker-compose up -d postgres redis
```

#### Option B: Local Installation

1. Install PostgreSQL 16
2. Create database:
   ```sql
   CREATE DATABASE etop;
   ```
3. Install Redis

### Step 5: Configure Environment Variables

Create `src/ETOP.API/appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=etop;Username=postgres;Password=your_password"
  },
  "Redis": {
    "Connection": "localhost:6379"
  },
  "Jwt": {
    "Key": "YourSuperSecretKeyAtLeast32CharactersLong!",
    "Issuer": "ETOP",
    "Audience": "ETOP",
    "ExpiryMinutes": 60
  },
  "Cors": {
    "Origins": "http://localhost:3000"
  }
}
```

### Step 6: Run Migrations

```bash
dotnet ef database update --project src/ETOP.Infrastructure --startup-project src/ETOP.API
```

### Step 7: Start API

```bash
dotnet run --project src/ETOP.API
```

API will be available at: `http://localhost:5000`

### Step 8: Start Frontend

```bash
cd client
npm run dev
```

Dashboard will be available at: `http://localhost:3000`

---

## 3. Running the Application

### Full Stack

```bash
# Terminal 1: Database
docker-compose up -d postgres redis

# Terminal 2: API
dotnet run --project src/ETOP.API

# Terminal 3: Frontend
cd client && npm run dev
```

### Quick Start Script

```bash
# Windows
.\scripts\start-dev.ps1

# Linux/Mac
./scripts/start-dev.sh
```

---

## 4. Running Tests

### All Tests

```bash
dotnet test
```

### Unit Tests Only

```bash
dotnet test --filter Category=Unit
```

### Architecture Tests Only

```bash
dotnet test --filter Category=Architecture
```

### Integration Tests Only

```bash
dotnet test --filter Category=Integration
```

### With Coverage

```bash
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover
```

### Frontend Tests

```bash
cd client
npm test
```

---

## 5. Database Migrations

### Creating a New Migration

```bash
dotnet ef migrations add MigrationName --project src/ETOP.Infrastructure --startup-project src/ETOP.API
```

### Applying Migrations

```bash
dotnet ef database update --project src/ETOP.Infrastructure --startup-project src/ETOP.API
```

### Reverting Migrations

```bash
dotnet ef database update PreviousMigration --project src/ETOP.Infrastructure --startup-project src/ETOP.API
```

### Notes

- `dotnet ef` tool may not resolve SDK in all environments
- If `dotnet ef` fails, create migrations manually as `.cs` files
- Always test migrations against a clean database

---

## 6. Environment Variables

### Required

| Variable | Description | Example |
|----------|-------------|---------|
| `Jwt__Key` | JWT signing key (32+ chars) | `YourSuperSecretKeyAtLeast32CharactersLong!` |
| `Cors__Origins` | Allowed CORS origins | `http://localhost:3000` |

### Optional

| Variable | Description | Default |
|----------|-------------|---------|
| `ConnectionStrings__DefaultConnection` | PostgreSQL connection | `Host=localhost;Database=etop` |
| `Redis__Connection` | Redis connection | `localhost:6379` |
| `Jwt__Issuer` | JWT issuer | `ETOP` |
| `Jwt__Audience` | JWT audience | `ETOP` |
| `Jwt__ExpiryMinutes` | Token expiry | `60` |

### Setting Environment Variables

#### Windows (PowerShell)

```powershell
$env:Jwt__Key="YourSuperSecretKeyAtLeast32CharactersLong!"
$env:Cors__Origins="http://localhost:3000"
```

#### Linux/Mac

```bash
export Jwt__Key="YourSuperSecretKeyAtLeast32CharactersLong!"
export Cors__Origins="http://localhost:3000"
```

---

## 7. Common Tasks

### Register a User

```bash
curl -X POST http://localhost:5000/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"email":"admin@etop.local","password":"Admin123!","displayName":"Admin"}'
```

### Login

```bash
curl -X POST http://localhost:5000/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"admin@etop.local","password":"Admin123!"}'
```

### Check Health

```bash
curl http://localhost:5000/health
```

### View Metrics

```bash
curl http://localhost:5000/metrics
```

---

## 8. Troubleshooting

### API Won't Start

**Symptom:** `dotnet run` fails with configuration error

**Solution:**
1. Verify `Jwt__Key` is set (minimum 32 characters)
2. Check database connection string
3. Verify PostgreSQL is running

### Database Connection Error

**Symptom:** `Connection refused` or `database does not exist`

**Solution:**
1. Verify PostgreSQL is running
2. Check connection string
3. Create database if it doesn't exist

### Frontend Won't Connect

**Symptom:** API calls fail with CORS error

**Solution:**
1. Verify `Cors__Origins` includes `http://localhost:3000`
2. Check API is running on port 5000
3. Restart both API and frontend

### Tests Failing

**Symptom:** `dotnet test` shows failures

**Solution:**
1. Run `dotnet restore`
2. Verify database is available for integration tests
3. Check test output for specific errors

### Migration Errors

**Symptom:** `dotnet ef` fails

**Solution:**
1. Verify EF Core tools installed: `dotnet tool install --global dotnet-ef`
2. Check project references
3. If SDK resolution fails, create migrations manually

---

## 9. Architecture Quick Reference

### Layer Dependencies

```
Domain ← Application ← Infrastructure ← API
```

### Key Directories

| Path | Contents |
|------|----------|
| `src/ETOP.Domain/` | Entities, Value Objects, Events |
| `src/ETOP.Application/` | Commands, Queries, Ports |
| `src/ETOP.Infrastructure/` | Persistence, Services |
| `src/ETOP.API/` | Controllers, Middleware |
| `src/ETOP.Tests/` | All tests |
| `architecture/` | Documentation |
| `client/` | Frontend |

---

## 10. Getting Help

| Resource | Location |
|----------|----------|
| Architecture Handbook | `architecture/handbook/` |
| Event Catalog | `architecture/catalogs/` |
| ADRs | `architecture/decisions/` |
| Troubleshooting | This guide, section 8 |
| Team Chat | Slack/Teams channel |
