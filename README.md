# SIGMA-TI-API

.NET 10 Web API for IoT device telemetry, alerts, and automation.

## Requirements

- .NET 10.0 SDK
- SQLite (for development)
- MQTT broker (e.g. Mosquitto) for device communication
- Docker (optional, for containerized deployment)

## Running the API

```bash
# Navigate to the project directory
cd SIGMA-TI-API/SIGMA-TI-API

# Set the JWT signing key (required, min 64 chars) — do NOT commit it
# PowerShell (User scope, persists across sessions):
#   [Environment]::SetEnvironmentVariable("Jwt__SecretKey", "<your-key>", "User")
# Or for the current session only:
#   $env:Jwt__SecretKey = "<your-key>"

# Run the API (DOTNET_JIT_DisableSecurity=1 is set in launchSettings.json)
dotnet run

# The API will be available at http://localhost:5068 (http profile)
```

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
2. Open browser to: `http://localhost:5068/swagger`
3. Use the Swagger UI to test all API endpoints
4. To authenticate via Swagger, click "Authorize" and enter your Bearer token in the format: `Bearer <your_access_token>`

## Running Tests

Set `DOTNET_JIT_DisableSecurity=1` before running tests (required on this machine).

### Unit Tests
```bash
$env:DOTNET_JIT_DisableSecurity=1
dotnet test SIGMA-TI-API.Tests/SIGMA-TI-API.Tests.csproj
```

### Integration Tests
```bash
$env:DOTNET_JIT_DisableSecurity=1
dotnet test SIGMA-TI-API.IntegrationTests/SIGMA-TI-API.IntegrationTests.csproj
```

> **Note:** Integration tests are hermetic: `CustomWebApplicationFactory` provides its own test JWT key and creates a unique SQLite file per factory instance (`sigma-ti-test-<guid>.db`), so parallel test classes no longer share a database.

### Coverage
Coverage is not measured by default. To collect:
```bash
dotnet test SIGMA-TI-API.Tests/SIGMA-TI-API.Tests.csproj --collect:"XPlat Code Coverage"
```

## Environment Variables

| Variable | Description | Default |
|----------|-------------|---------|
| `DOTNET_JIT_DisableSecurity` | Required Jit security disable flag | `1` (set in launchSettings) |
| `ASPNETCORE_ENVIRONMENT` | Application environment | Development |
| `ConnectionStrings__DefaultConnection` | Database connection string | Data Source=sigma-ti.db |
| `Jwt__SecretKey` | JWT signing key (min 64 chars), **required** | (none — set before running) |
| `Mqtt__Host` / `Mqtt__Port` | MQTT broker endpoint | localhost:1883 |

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
