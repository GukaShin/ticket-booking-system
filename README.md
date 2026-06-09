# TicketWave — Real-Time High-Load Ticket Booking System

A production-grade, Ticketmaster-style ticket booking platform built to demonstrate strong **.NET backend engineering**: real-time communication, concurrency control, distributed architecture, caching, background processing, authentication, logging, metrics, Docker, and Clean Architecture.

Users can register, log in, browse events, view a **live seat map**, reserve a seat for **2 minutes**, simulate payment, and buy a ticket. The system **prevents double booking even when 1,000+ users try to grab the same seats at the same time** — proven with a k6 stress test below.

---

## Highlights

- **No double booking under load** — verified: 1,200 concurrent users, ~28,000 requests, **exactly 20 seats** reserved from a 20-seat pool, 0 double-bookings.
- **Real-time seat map** via SignalR with a Redis backplane (works across multiple API instances).
- **2-minute holds** with automatic expiry via a background sweeper.
- **Asynchronous payment** processing through RabbitMQ (MassTransit).
- **Observability**: Serilog structured logs, OpenTelemetry metrics, Prometheus scraping, Grafana dashboard.
- **Clean Architecture** (Domain / Application / Infrastructure / Api / Worker) on .NET 9.
- **One-command run** with Docker Compose, plus a .NET Aspire AppHost for local orchestration.

---

## Tech Stack

| Concern            | Technology |
|--------------------|------------|
| API                | ASP.NET Core 9 Web API |
| ORM / DB           | EF Core 9 + **PostgreSQL** (Npgsql) |
| Cache / Locks / Backplane | **Redis** (StackExchange.Redis) |
| Messaging          | **RabbitMQ** via MassTransit |
| Real-time          | **SignalR** + Redis backplane |
| Auth               | **JWT** (access + refresh), roles `User` / `Admin` |
| Logging            | **Serilog** (console + rolling file) |
| Metrics            | **OpenTelemetry** → Prometheus → **Grafana** |
| Orchestration      | **Docker Compose** + **.NET Aspire** |
| Frontend           | **React + Vite + TypeScript** |
| Load testing       | **k6** |

---

## Architecture

```mermaid
flowchart LR
    subgraph client [Client]
        FE["React SPA (Vite)"]
    end

    subgraph api [TicketSystem.Api]
        Ctrl[Controllers]
        Hub["SignalR SeatHub"]
        MW["Request counter + exception + Serilog"]
    end

    subgraph worker [TicketSystem.Worker]
        Consumer["PaymentRequested consumer"]
        Sweeper["Reservation expiry sweeper"]
    end

    subgraph infra [Backing services]
        PG[("PostgreSQL")]
        RD[("Redis")]
        MQ[("RabbitMQ")]
    end

    subgraph obs [Observability]
        Prom[Prometheus]
        Graf[Grafana]
    end

    FE -- "REST + JWT" --> Ctrl
    FE -- "WebSocket" --> Hub
    Ctrl --> PG
    Ctrl --> RD
    Ctrl -- "PaymentRequested" --> MQ
    MQ --> Consumer
    Consumer --> PG
    Consumer -- "broadcast via backplane" --> RD
    Sweeper --> PG
    Hub <-- "backplane" --> RD
    Consumer -. "SeatConfirmed/Released" .-> Hub
    Prom -- "scrape /metrics" --> api
    Graf --> Prom
```

---

## How double booking is prevented (the core challenge)

Defense in depth, with the **database as the single source of truth**:

```mermaid
flowchart TD
    A["POST /api/seats/id/reserve"] --> B["Acquire Redis lock SET NX seat-lock:id"]
    B -->|held by another| X["409 Conflict (blocked counter++)"]
    B -->|acquired| C["Atomic UPDATE Seats SET Reserved WHERE Id=id AND Status=Available"]
    C -->|rows affected = 0| X
    C -->|rows affected = 1| D["Insert Reservation, ExpiresAt = now + 2 min"]
    D --> E["Invalidate cache, release lock"]
    E --> F["Broadcast SeatUpdated via SignalR"]
    F --> G["Client shows 2-minute countdown"]
```

1. **Atomic conditional UPDATE (authoritative).** Reservation is a single SQL statement:
   `UPDATE "Seats" SET "Status"=Reserved, ... WHERE "Id"=@id AND "Status"=Available`.
   Only the one request whose **rows-affected = 1** wins. This alone guarantees correctness.
   See [`SeatRepository.cs`](src/TicketSystem.Infrastructure/Persistence/SeatRepository.cs).
2. **Redis distributed lock** per seat serializes hot contention and rejects losers fast (before touching the DB).
3. **EF Core optimistic concurrency** via PostgreSQL `xmin` as a backstop for any tracked updates.
4. **Confirmed seats can never be re-reserved** — the `WHERE Status=Available` clause makes it impossible.

Reservation logic: [`ReservationService.cs`](src/TicketSystem.Application/Services/ReservationService.cs).

---

## Business rules implemented

- A user can reserve an **available** seat; it immediately becomes unavailable to others.
- A hold lasts **exactly 2 minutes** (`Reservation:HoldSeconds = 120`).
- If payment isn't completed in time, the hold **expires** and the seat returns to **Available** (background sweeper, broadcast live).
- On successful payment the seat becomes **Confirmed** and a **Ticket** is issued.
- A **Confirmed** seat can never be reserved again.

---

## Project structure

```
TicketSystem.sln
  src/
    TicketSystem.Domain/           # Entities, enums (no dependencies)
    TicketSystem.Application/      # DTOs, interfaces, services, metrics, validation
    TicketSystem.Infrastructure/   # EF Core, Redis, RabbitMQ, JWT, SignalR, sweeper
    TicketSystem.Api/              # Controllers, hub mapping, middleware, auth, Prometheus
    TicketSystem.Worker/           # Payment consumer + reservation-expiry sweeper
    TicketSystem.AppHost/          # .NET Aspire orchestrator
    TicketSystem.ServiceDefaults/  # Aspire shared (OTel, health checks)
  frontend/                        # React + Vite + TypeScript SPA
  loadtests/                       # k6 reservation-storm test
  docker/                          # Dockerfiles, Prometheus + Grafana provisioning
  docker-compose.yml
```

---

## Getting started

### Option A — Docker Compose (recommended, one command)

```bash
docker compose up -d --build
```

| Service     | URL |
|-------------|-----|
| Frontend    | http://localhost:3000 |
| API (Swagger) | http://localhost:5080/swagger |
| API metrics | http://localhost:5080/metrics |
| RabbitMQ UI | http://localhost:15672 (guest / guest) |
| Prometheus  | http://localhost:9090 |
| Grafana     | http://localhost:3001 (admin / admin) → dashboard "Ticket System Overview" |

Stop everything: `docker compose down` (add `-v` to drop the database volume).

### Option B — .NET Aspire (local dev orchestration)

Requires the .NET 9 SDK and the Aspire workload/CLI.

```bash
dotnet run --project src/TicketSystem.AppHost
```

The Aspire dashboard launches Postgres, Redis, RabbitMQ, the API, the Worker, and the React app, wiring connection strings automatically.

### Option C — Run pieces locally

```bash
# Infra only
docker run -d -p 5432:5432 -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=ticketdb postgres:16-alpine
docker run -d -p 6379:6379 redis:7-alpine
docker run -d -p 5672:5672 -p 15672:15672 rabbitmq:3-management-alpine

# App
dotnet run --project src/TicketSystem.Api      # http://localhost:5080
dotnet run --project src/TicketSystem.Worker
cd frontend && npm install && npm run dev       # http://localhost:5173
```

### Default seeded accounts

| Role  | Email                | Password   |
|-------|----------------------|------------|
| Admin | `admin@ticket.local` | `Admin123!` |
| User  | `user@ticket.local`  | `User123!`  |

The database auto-migrates and seeds three events with seat maps on first API startup.

---

## API overview

| Method | Route | Auth | Purpose |
|--------|-------|------|---------|
| POST | `/api/auth/register` | – | Create account |
| POST | `/api/auth/login` | – | Login (returns JWT + refresh) |
| POST | `/api/auth/refresh` | – | Rotate tokens |
| GET  | `/api/events` | – | List events (Redis-cached) |
| GET  | `/api/events/{id}` | – | Event detail + seat map |
| GET  | `/api/events/{id}/seats` | – | Seat map |
| POST | `/api/events` | Admin | Create event + generate seats |
| POST | `/api/seats/{id}/reserve` | User | Reserve a seat for 2 min |
| GET  | `/api/reservations/me` | User | My reservations/tickets |
| POST | `/api/payments` | User | Pay (async via RabbitMQ) |
| GET  | `/api/admin/stats` | Admin | Live dashboard stats |
| WS   | `/hubs/seats` | optional | SignalR live seat updates |

---

## Load testing — proving no double booking

The k6 test [`loadtests/reserve-storm.js`](loadtests/reserve-storm.js) creates a fresh event with a tiny pool of seats, then unleashes 1,200 virtual users that all fight over those seats. The critical threshold asserts that **the number of successful reservations never exceeds the number of seats**.

```bash
docker run --rm -e API_URL=http://host.docker.internal:5080 \
  -v "$PWD/loadtests:/scripts" grafana/k6 run /scripts/reserve-storm.js
```

### Measured result (1,200 VUs, 20-seat pool, 30s)

```
reserved_total ........... 'count<=20'  count=20   ✓   <- exactly one reservation per seat
http_req_failed .......... 'rate<0.02'  rate=0.52% ✓
blocked_total ............ 27,748   (correctly returned 409 Conflict)
http_reqs ................ 27,918   (~903 req/s)
Seats held after storm ... 20/20 (must be <= 20)
```

**20 seats, 20 winners, 27,748 losers — zero double bookings.** Tune scale with `-e VUS=2000 -e SEATS=50`.

---

## Observability

- **Logs** — Serilog writes structured JSON to console and rolling files (`logs/`). Request logging + correlation via `UseSerilogRequestLogging`.
- **Metrics** — OpenTelemetry collects ASP.NET Core, HTTP, runtime, and custom meters
  (`ticket_reservations_total`, `ticket_double_booking_blocked_total`, `ticket_payments_*`). Exposed at `/metrics`.
- **Prometheus** scrapes the API every 5s; **Grafana** auto-provisions a "Ticket System Overview" dashboard.
- **Request counter** — every `/api/*` request is counted in Redis (shared across instances) and surfaced on the Admin dashboard.

---

## Notes

- Targets **.NET 9** (the installed SDK); the design is otherwise identical to the .NET 8 plan.
- Payment is a **simulation** (configurable success rate / latency under `Payment` settings) — no real gateway.
- Under extreme bursts a tiny fraction of requests may receive a transient 5xx (DB pool pressure); the double-booking guarantee is never affected.
