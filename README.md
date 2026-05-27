# Bus Ticket System

A full-stack bus ticket booking web application built with ASP.NET Core MVC. Users can search trips, select seats, and purchase tickets. Admins manage trips, users, and monitor system logs in real time.

## Features

- **User Authentication** — Register/login with ASP.NET Identity, role-based access (Admin / User)
- **JWT API Auth** — REST API endpoints secured with JWT Bearer tokens
- **Trip Search & Booking** — Search trips by route and date, choose seat by gender preference
- **QR Code Tickets** — Each ticket gets a unique QR code upon purchase
- **Admin Panel** — Create/edit/delete trips, manage users and roles, view all tickets
- **Real-time Logging** — Live log stream via SignalR
- **Background Jobs** — Hangfire scheduled jobs (hourly cancelled-ticket reports, minutely heartbeat)
- **Redis Caching** — Distributed cache for performance
- **NLog** — Structured application logging

## Tech Stack

| Layer | Technology |
|-------|-----------|
| Framework | ASP.NET Core 9 MVC |
| Database | SQL Server + Entity Framework Core |
| Auth | ASP.NET Identity + JWT Bearer |
| Real-time | SignalR |
| Background Jobs | Hangfire |
| Caching | Redis (StackExchange.Redis) |
| Logging | NLog |
| Frontend | Razor Views, Bootstrap 5 |

## Project Structure

```
├── Controllers/
│   ├── TripsController.cs        # Trip search, seat selection, booking
│   ├── TripsApiController.cs     # REST API for trips (JWT protected)
│   ├── TicketsApiController.cs   # REST API for tickets (JWT protected)
│   ├── AdminController.cs        # Admin panel
│   ├── AuthController.cs         # JWT token endpoint
│   ├── AccountController.cs      # Login / Register
│   ├── DashboardController.cs    # User dashboard
│   └── UsersController.cs        # User management (Admin only)
├── Models/                       # Entity and ViewModel classes
├── Data/                         # ApplicationDbContext + seed data
├── Services/                     # QrCodeService, ReportService, HeartbeatService
├── Hubs/                         # SignalR hubs (LoggingHub, SessionHub)
├── Migrations/                   # EF Core migrations
└── Views/                        # Razor views
```

## Getting Started

### Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download)
- SQL Server (LocalDB is fine for development)
- Redis (optional — app falls back to localhost:6379)

### Setup

1. Clone the repository:
   ```bash
   git clone https://github.com/fatihtaskinnn35/Bus-Ticket-System.git
   cd Bus-Ticket-System
   ```

2. Copy the example config and fill in your values:
   ```bash
   cp appsettings.example.json appsettings.json
   ```

3. Update `appsettings.json`:
   - Set your SQL Server connection string
   - Set a strong `Jwt:Key`

4. Apply database migrations:
   ```bash
   dotnet ef database update
   ```

5. Run the application:
   ```bash
   dotnet run
   ```

6. Navigate to `https://localhost:7092`

### Default Admin Account

| Field | Value |
|-------|-------|
| Username | `fatih` |
| Password | `Fatih123!` |

> The admin account and sample trip data are seeded automatically on first run.

## API Endpoints

Obtain a JWT token first:

```http
POST /api/auth/login
Content-Type: application/json

{ "username": "fatih", "password": "Fatih123!" }
```

Then use the token in the Authorization header:

```http
GET /api/trips
Authorization: Bearer <token>

GET /api/tickets
Authorization: Bearer <token>
```

## Author

**Fatih Taşkın** — Computer Engineering Student @ Bandırma Onyedi Eylül University  
GitHub: [@fatihtaskinnn35](https://github.com/fatihtaskinnn35)
