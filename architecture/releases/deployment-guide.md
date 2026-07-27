# Deployment Guide

**ETOP — Enterprise Telecom Observability Platform**
**Version:** 0.7.0
**Target Audience:** DevOps / Platform Team

---

## 1. Prerequisites

### Required Software

| Software | Version | Purpose |
|----------|---------|---------|
| .NET SDK | 8.0+ | Build and run API/Worker |
| Docker Desktop | 4.x+ | Run PostgreSQL, Redis |
| Node.js | 18+ | Build dashboard frontend |
| Git | 2.x+ | Clone repository |

### Required Hardware

| Component | Minimum | Recommended |
|-----------|---------|-------------|
| CPU | 2 cores | 4 cores |
| RAM | 4 GB | 8 GB |
| Disk | 20 GB | 50 GB |
| Network | 100 Mbps | 1 Gbps |

### Required Access

| Access | Purpose |
|--------|---------|
| Serial port (COM/USB) | Connect IsatDock 2 |
| Port 5000 (HTTP) | API endpoint |
| Port 3000 (HTTP) | Dashboard dev server |
| Port 5432 (PostgreSQL) | Database |
| Port 6379 (Redis) | Cache |

---

## 2. Installation

### Step 1: Clone Repository

```bash
git clone <repository-url> ETOP
cd ETOP
```

### Step 2: Start Infrastructure

```bash
docker-compose -f docker-compose.yml up -d
```

Verify services are running:

```bash
docker-compose ps
# Should show: etop-postgres, etop-redis (both healthy)
```

### Step 3: Configure Environment Variables

Create a `.env` file in the project root:

```bash
# JWT Key (REQUIRED - minimum 32 characters)
Jwt__Key=YourSuperSecretJwtKeyAtLeast32CharactersLong!

# CORS Origins (frontend URL)
Cors__Origins=http://localhost:3000

# Database (optional - defaults to localhost)
# ConnectionStrings__DefaultConnection=Host=localhost;Port=5432;Database=etop;Username=postgres;Password=postgres

# Redis (optional - defaults to localhost)
# ConnectionStrings__Redis=localhost:6379
```

**CRITICAL:** The `Jwt__Key` variable is mandatory. The application will crash without it.

### Step 4: Build and Run API

```bash
cd src/ETOP.API
dotnet run
```

The API will:
1. Connect to PostgreSQL
2. Run database migrations automatically
3. Seed initial data (roles, permissions, organization)
4. Start listening on `http://localhost:5000`

Verify API is running:

```bash
curl http://localhost:5000/
# Should return: {"name":"ETOP API","version":"0.7.0","status":"running","health":"/health"}
```

### Step 5: Register First User

```bash
curl -X POST http://localhost:5000/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{
    "email": "admin@etop.local",
    "password": "Admin123!",
    "displayName": "Admin User"
  }'
```

### Step 6: Build and Run Dashboard

```bash
cd client
npm install
npm run dev
```

Dashboard available at: `http://localhost:3000`

### Step 7: Login

1. Open `http://localhost:3000`
2. Enter email: `admin@etop.local`
3. Enter password: `Admin123!`
4. Click "Sign In"

---

## 3. Production Deployment

### Option A: Bare Metal

```bash
# Build
dotnet publish src/ETOP.API -c Release -o ./publish/api
dotnet publish src/ETOP.Worker -c Release -o ./publish/worker

# Run API
cd publish/api
dotnet ETOP.API.dll

# Run Worker (separate terminal)
cd publish/worker
dotnet ETOP.Worker.dll
```

### Option B: Docker (requires Dockerfile)

```dockerfile
# Dockerfile for API
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 5000

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish src/ETOP.API -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "ETOP.API.dll"]
```

```bash
# Build and run
docker build -t etop-api .
docker run -p 5000:5000 \
  -e Jwt__Key=YourSecretKeyHere! \
  -e ConnectionStrings__DefaultConnection="Host=etop-postgres;Database=etop;Username=postgres;Password=postgres" \
  etop-api
```

### Option C: Docker Compose (Full Stack)

Extend `docker-compose.yml` with API and Worker services:

```yaml
services:
  api:
    build:
      context: .
      dockerfile: Dockerfile
    ports:
      - "5000:5000"
    environment:
      - Jwt__Key=${JWT_KEY}
      - ConnectionStrings__DefaultConnection=Host=postgres;Database=etop;Username=postgres;Password=postgres
      - ConnectionStrings__Redis=redis:6379
      - Cors__Origins=http://localhost:3000
    depends_on:
      postgres:
        condition: service_healthy
      redis:
        condition: service_healthy
```

---

## 4. Configuration Reference

### Environment Variables

| Variable | Type | Default | Description |
|----------|------|---------|-------------|
| `Jwt__Key` | string | *(empty)* | **REQUIRED.** JWT signing key (min 32 chars) |
| `Jwt__Issuer` | string | `ETOP` | Token issuer |
| `Jwt__Audience` | string | `ETOP` | Token audience |
| `Jwt__ExpiresInMinutes` | int | `15` | Token lifetime |
| `ConnectionStrings__DefaultConnection` | string | `Host=localhost;...` | PostgreSQL connection |
| `ConnectionStrings__Redis` | string | `localhost:6379` | Redis connection |
| `Cors__Origins` | string[] | `["http://localhost:3000"]` | Allowed CORS origins |
| `ASPNETCORE_ENVIRONMENT` | string | `Production` | Environment name |

### Ports

| Service | Port | Protocol | Description |
|---------|------|----------|-------------|
| API | 5000 | HTTP | REST API |
| Dashboard | 3000 | HTTP | React dev server |
| PostgreSQL | 5432 | TCP | Database |
| Redis | 6379 | TCP | Cache |
| RabbitMQ | 5672 | TCP | Message broker (unused) |
| RabbitMQ UI | 15672 | HTTP | Management UI |

---

## 5. Verification

### Health Checks

```bash
# API health (PostgreSQL + Redis)
curl http://localhost:5000/health

# Simple health check
curl http://localhost:5000/api/health

# Metrics
curl http://localhost:5000/metrics
```

### Authentication

```bash
# Register
curl -X POST http://localhost:5000/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"email":"test@etop.local","password":"Test123!","displayName":"Test User"}'

# Login
curl -X POST http://localhost:5000/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"test@etop.local","password":"Test123!"}'

# Use token
TOKEN=<paste-token-from-login>
curl http://localhost:5000/api/devices \
  -H "Authorization: Bearer $TOKEN"
```

### Telemetry

```bash
# Ingest telemetry point
curl -X POST http://localhost:5000/api/telemetry \
  -H "Content-Type: application/json" \
  -d '{
    "deviceId": "<device-guid>",
    "streamName": "signal-quality",
    "metricName": "rssi",
    "value": 18,
    "unit": "dBm"
  }'

# Query telemetry
curl "http://localhost:5000/api/telemetry/latest?deviceId=<device-guid>"
```

---

## 6. Troubleshooting

| Problem | Solution |
|---------|----------|
| App crashes on startup | Set `Jwt__Key` environment variable |
| "Connection refused" to PostgreSQL | Verify Docker container is running: `docker ps` |
| CORS errors in browser | Set `Cors__Origins` to frontend URL |
| Serial port permission denied | Add user to `dialout` group (Linux) or run as admin (Windows) |
| "Token expired" errors | Check `Jwt__ExpiresInMinutes` setting |
| Dashboard shows no data | Verify API is running and user is logged in |
