# SIGMA-TI-API

.NET 10 Web API for IoT device telemetry, alerts, and automation.

## Requirements

- .NET 10.0 SDK
- **PostgreSQL** (required — the API refuses to start without it)
- MQTT broker (e.g. Mosquitto) for device communication
- Docker (required to run the integration tests, which use Testcontainers)

## Running the API

The API validates its configuration at startup and **will not boot** if the
database connection string or the JWT signing key is missing or too short. This
is deliberate: a half-configured API must fail loudly rather than serve traffic
with broken authentication.

```bash
cd SIGMA-TI-API/SIGMA-TI-API

# 1. Database connection string (required)
$env:ConnectionStrings__DefaultConnection = "Host=localhost;Port=5432;Database=sigma_ti;Username=postgres;Password=postgres"

# 2. JWT signing key (required, min 64 bytes) — never committed
$env:Jwt__SecretKey = "<your-key-at-least-64-bytes-long>"

# Persist for your user profile instead of per session:
#   [Environment]::SetEnvironmentVariable("ConnectionStrings__DefaultConnection", "...", "User")
#   [Environment]::SetEnvironmentVariable("Jwt__SecretKey", "...", "User")

dotnet run
```

Generate a suitable key with:

```bash
dotnet user-secrets set "Jwt:SecretKey" "$(openssl rand -base64 48)"
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=sigma_ti;Username=postgres;Password=postgres"
```

On start-up the API applies any pending EF Core migrations, retrying for up to
~2 minutes so it can wait for PostgreSQL to become available.

The API will be available at http://localhost:5068 (http profile).
Swagger UI is served at the **root** path `/`, not `/swagger`.


## MQTT Integration

The API connects to an MQTT broker (configured in `appsettings.json` → `Mqtt`):

| Topic | Direction | Purpose |
|-------|-----------|---------|
| `sigma/devices/{id}/telemetry` | In | Device sensor readings |
| `sigma/devices/{id}/status` | In | Device online/offline status |
| `sigma/devices/{id}/alerts` | Out | Alert notifications |
| `sigma/devices/{id}/commands` | Out | Actuator commands (automation) |

Persistent connection runs as a hosted background service with reconnect backoff.

## Alert Engine

Alerts are generated from three sources:

1. **Telemetry thresholds** (`AlertThresholds:Rules` in appsettings) — warning/critical per sensor type
2. **Device offline monitoring** (`DeviceMonitorService`) — Info/Warning/Critical by minutes since `LastSeen`
3. **Sensor silence monitoring** (`SensorMonitorService`) — Warning/Critical by minutes since last telemetry

Automation rule failures also create `AutomationFailure` alerts (via `IAlertEngineService`).

Cooldowns (default 5 min, `Monitoring:AlertCooldownMinutes`) prevent duplicate alerts. Thresholds and enable flags are configurable:

```json
"Monitoring": {
  "DeviceWarningMinutes": 2,
  "DeviceOfflineMinutes": 5,
  "DeviceCriticalMinutes": 10,
  "SensorWarningMinutes": 5,
  "SensorOfflineMinutes": 10,
  "AlertCooldownMinutes": 5,
  "EnableTelemetryThresholdAlerts": true,
  "EnableDeviceOfflineAlerts": true,
  "EnableSensorOfflineAlerts": true,
  "EnableAutomationFailureAlerts": true
}
```

## Realtime Events (SSE)

Internal event hub streams domain events to browsers via **Server-Sent Events** (no WebSocket/SignalR).

```
Telemetry / Alerts / Automation / Device+Sensor Monitor
        ↓  IRealtimeEventService.Publish
RealtimeEventService (singleton, bounded Channel per client)
        ↓  GET /api/events/stream  (JWT required)
EventSource in Vue (future phase)
```

### Endpoint

| Method | Endpoint | Auth | Format |
|--------|----------|------|--------|
| GET | `/api/events/stream` | Bearer JWT | `text/event-stream` |

Optional query filter (comma-separated SSE names):

```
GET /api/events/stream?types=telemetry,alert
```

Valid types: `telemetry`, `alert`, `device-status`, `sensor-status`, `automation`, `automation-failed`

### Event types

| Enum | SSE `event:` | Producer |
|------|--------------|----------|
| `TelemetryReceived` | `telemetry` | TelemetryMqttConsumer |
| `AlertCreated` | `alert` | AlertEngineService |
| `DeviceStatusChanged` | `device-status` | DeviceStatusMqttConsumer, DeviceMonitorService |
| `SensorStatusChanged` | `sensor-status` | SensorMonitorService |
| `AutomationExecuted` | `automation` | AutomationEngineService |
| `AutomationFailed` | `automation-failed` | AutomationEngineService |

### SSE frame format

```
event: telemetry
id: <eventId>
data: {"deviceId":1,"sensorId":2,"sensorType":"temperature","value":36.5,"unit":"C"}
```

### Backpressure

Each client gets a **bounded channel (capacity 100, DropOldest)**. A slow client only loses its own oldest events; publishers and other clients are never blocked. Drops are counted and logged at Debug.

### Example (browser / Vue-ready)

```js
const token = localStorage.getItem('accessToken');
const es = new EventSource(`/api/events/stream?types=telemetry,alert&token=${token}`);
// Note: EventSource cannot set headers; for header-based JWT, use fetch-based SSE
// polyfill or proxy. Documented approach: query token is NOT used here — use
// Authorization header via a streaming fetch:

async function connectSSE(token) {
  const res = await fetch('/api/events/stream', {
    headers: { Authorization: `Bearer ${token}`, Accept: 'text/event-stream' }
  });
  const reader = res.body.getReader();
  const decoder = new TextDecoder();
  while (true) {
    const { done, value } = await reader.read();
    if (done) break;
    console.log(decoder.decode(value));
  }
}
```

Handlers: `telemetry`, `alert`, `device-status`, `sensor-status`, `automation`, `automation-failed`.

### Troubleshooting

| Symptom | Cause | Fix |
|---------|-------|-----|
| 401 on stream | Missing/expired JWT | Login first; send `Authorization: Bearer` |
| No events | No producers or filter mismatch | Check MQTT/monitors running; verify `?types=` |
| Proxy buffering | Nginx/etc buffering SSE | `X-Accel-Buffering: no` already set; disable proxy_buffering |
| Memory growth | Subscriptions not disposed | Client disconnect cancels token → subscription disposed in `finally` |

## Running Swagger/OpenAPI

1. Start the API: `dotnet run`
2. Open browser to: `http://localhost:5068/` (the UI is mounted at the root, not at `/swagger`)
3. Use the Swagger UI to test all API endpoints
4. To authenticate via Swagger, click "Authorize" and enter your Bearer token in the format: `Bearer <your_access_token>`

## Running Tests

### Unit Tests
```bash
dotnet test SIGMA-TI-API.Tests/SIGMA-TI-API.Tests.csproj
```

### Integration Tests
```bash
dotnet test SIGMA-TI-API.IntegrationTests/SIGMA-TI-API.IntegrationTests.csproj
```

> **Note:** Integration tests are hermetic. `CustomWebApplicationFactory` starts a
> throwaway `postgres:17-alpine` container through **Testcontainers**, so no external
> database is needed and every test class gets its own isolated instance. Each factory
> supplies its own test JWT key and its own connection string, so tests exercise the
> same Npgsql wiring as production rather than overriding the `DbContext`.
>
> This requires a running Docker daemon. Containers are removed automatically after
> each test class finishes.


### Coverage
Coverage is not measured by default. To collect:
```bash
dotnet test SIGMA-TI-API.Tests/SIGMA-TI-API.Tests.csproj --collect:"XPlat Code Coverage"
```

## Environment Variables

| Variable | Description | Default |
|----------|-------------|---------|
| `ASPNETCORE_ENVIRONMENT` | Application environment | Development |
| `ConnectionStrings__DefaultConnection` | PostgreSQL connection string, **required** | (none — API will not start) |
| `Jwt__SecretKey` | JWT signing key (min 64 bytes), **required** | (none — API will not start) |
| `Mqtt__Host` / `Mqtt__Port` | MQTT broker endpoint | localhost:1883 |
| `Cors__AllowedOrigins__0` | Extra allowed CORS origin (repeatable) | (none — cross-origin denied) |
| `RateLimiting__AuthPermitLimit` | Auth requests allowed per window | 10 |
| `RateLimiting__AuthWindowSeconds` | Auth rate limit window | 60 |

Secrets are never read from `appsettings.json`; supply them via environment
variables, user secrets, or your platform's secret store.

## Security Notes

- **Fail-fast startup** — the API refuses to boot without a valid database
  connection string or a JWT key of at least 64 bytes, instead of starting with
  broken authentication.
- **Deny by default** — a fallback authorization policy requires an authenticated
  user on every endpoint that lacks an explicit `[Authorize]`. The probe endpoint
  `/health` is explicitly `AllowAnonymous()`.
- **Role separation** — user management (`/api/users` CRUD) and roles require the
  `Admin` role; self-service profile endpoints only require authentication.
- **Rate limiting** — `/api/auth/login` and `/api/auth/register` are throttled per
  window, returning `429` with a `Retry-After` header.
- **CORS** — only origins listed in `Cors:AllowedOrigins` are accepted, so the SSE
  event stream is reachable from a configured frontend but not from arbitrary sites.
- **Error responses** — unexpected exceptions return a generic message; the real
  exception is logged server-side rather than leaked to the client.


## Project Structure

```
SIGMA-TI-API/
├── SIGMA-TI-API/                    # Main Web API project
│   ├── Controllers/                 # API controllers
│   ├── Middleware/                  # Custom middleware
│   ├── Program.cs                   # Application entry point
│   ├── appsettings.json             # Configuration (Mqtt, Monitoring, AlertThresholds)
│   └── Properties/launchSettings.json
├── SIGMA-TI-API.Domain/             # Entities, Enums
├── SIGMA-TI-API.Application/        # Services, DTOs, Validators, Automation, Monitoring, Mqtt, Realtime
├── SIGMA-TI-API.Infrastructure/     # EF Core, Repositories, Mqtt, Monitoring (hosted services)
├── SIGMA-TI-API.Tests/              # Unit tests (xUnit + Moq + FluentAssertions)
├── SIGMA-TI-API.IntegrationTests/   # Integration tests (WebApplicationFactory)
└── README.md
```

## Available Endpoints

| Method | Endpoint | Description | Auth Required |
|--------|----------|-------------|---------------|
| POST | `/api/auth/register` | Register a new user | No |
| POST | `/api/auth/login` | Login with credentials | No |
| POST | `/api/auth/refresh` | Refresh access token | No |
| POST | `/api/auth/logout` | Logout and invalidate refresh token | No |
| GET | `/api/auth/me` | Get authenticated user profile | Yes |
| GET | `/api/events/stream` | Realtime SSE event stream | Yes |
| GET | `/health` | Health check (includes MQTT) | No |

## Authentication

All protected endpoints require a Bearer token in the Authorization header:

```
Authorization: Bearer <access_token>
```

1. Register a user via `/api/auth/register`
2. Login via `/api/auth/login` to get access and refresh tokens
3. Use the access token for protected endpoints
4. Refresh the access token via `/api/auth/refresh` when it expires
5. Logout via `/api/auth/logout` to invalidate the refresh token

## License

MIT License
