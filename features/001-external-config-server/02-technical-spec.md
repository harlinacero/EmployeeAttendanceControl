# 001 External Config Server — Technical Specification

> Status: Approved (2026-11-28)
> Based on: `01-business-spec.md` (Approved 2026-11-28)
> Reference implementation followed: `docker-compose.override.yml` (existing env-var pattern) + `ms.users/ms.users.api/Program.cs` (IOptions wiring)

## 1. Overview

A **Spring Cloud Config Server** (Docker image, no `.csproj`) is added to the compose stack as `ms.config.server`. It serves YAML configuration files from a local directory (`ms.config/config-repo/`), indexed by **application name** and **profile** (environment). Every .NET service adds the `Steeltoe.Configuration.ConfigServer` ⚠️ package and calls `builder.Configuration.AddConfigServer()` before `builder.Build()`. On start-up each service fetches its matching profile from the config server and merges the values into the existing `IConfiguration` pipeline—so all existing `IOptions<T>` bindings work without code changes. Secrets (connection-string passwords, the Anthropic API key) remain in environment variables as today.

A `# TODO` block in `ms.config/README.md` documents the intent to move `config-repo/` to a dedicated external git repository in a future iteration.

---

## 2. Components by layer

### New folder: `ms.config/` (not a .NET project)

```
ms.config/
├── README.md                        # TODO note + onboarding instructions
└── config-repo/
    ├── application.yml              # shared defaults for ALL services, ALL environments
    ├── dev/
    │   ├── ms-users.yml
    │   ├── ms-employees.yml
    │   ├── ms-attendances.yml
    │   ├── ms-gateway.yml
    │   └── ms-assistant.yml
    ├── qs/
    │   ├── ms-users.yml
    │   ├── ms-employees.yml
    │   ├── ms-attendances.yml
    │   ├── ms-gateway.yml
    │   └── ms-assistant.yml
    ├── pre-production/
    │   ├── ms-users.yml
    │   ├── ms-employees.yml
    │   ├── ms-attendances.yml
    │   ├── ms-gateway.yml
    │   └── ms-assistant.yml
    └── production/
        ├── ms-users.yml
        ├── ms-employees.yml
        ├── ms-attendances.yml
        ├── ms-gateway.yml
        └── ms-assistant.yml
```

The server is configured for the **native** (filesystem) backend with `SPRING_CLOUD_CONFIG_SERVER_NATIVE_SEARCH_LOCATIONS=file:/config,file:/config/{profile}`. When a service requests profile `dev`, the server resolves `{profile}` → `dev` and looks for `{application-name}.yml` first in `/config` (shared `application.yml` base), then in `/config/dev` (environment-specific files). Later search locations override earlier ones, so the profile folder wins over the root.

### Compose infrastructure

- **(+) `docker-compose.yml`** — add `ms.config.server` service entry (image + build context).
- **(~) `docker-compose.override.yml`** — add `ms.config.server` override (volume mount, env vars, port, healthcheck); add `depends_on: ms.config.server` and config server URI env var to every .NET service.

### All five .NET services (`ms.users`, `ms.employees`, `ms.attendances`, `ms.gateway`, `ms.assistant`)

Each service gets the same set of changes:

| File | Change |
|------|--------|
| `<svc>.api/appsettings.json` | Add `spring:application:name` and `spring:cloud:config` block |
| `<svc>.api/Program.cs` | Add `builder.Configuration.AddConfigServer()` before `builder.Build()` |
| `<svc>.api/<svc>.api.csproj` | Add `<PackageReference Include="Steeltoe.Configuration.ConfigServer" />` |

No changes to controllers, handlers, repositories, mappers or domain. All `IOptions<T>` bindings are unchanged.

### `Directory.Packages.props`

- **(~)** Add `⚠️ Steeltoe.Configuration.ConfigServer` version entry (new dependency — team decision required).

---

## 3. API contract

This feature introduces no new HTTP endpoints. The Spring Cloud Config Server exposes its own REST API (used only by Steeltoe internally); no service-to-service call is added.

---

## 4. Data model & persistence

No database changes. The config server uses a filesystem backend (`ms.config/config-repo/`).

### Config file contents (non-secret settings only)

**`config-repo/application.yml`** — shared defaults for every service and every environment:
```yaml
AllowedHosts: "*"
Logging:
  LogLevel:
    Default: Information
    Microsoft.AspNetCore: Warning
```

---

**`config-repo/dev/ms-users.yml`**:
```yaml
DatabaseSettings:
  Hostname: ms.cassandra.db
  Port: "9042"
  Keyspace: kusers
Authentication:
  JWT:
    Issuer: ms.users
    PrivateKeyPath: /keys/jwt-signing.pem
    AccessTokenMinutes: 15
  Session:
    IdleDays: 7
    AbsoluteDays: 30
```

**`config-repo/dev/ms-employees.yml`**:
```yaml
Authentication:
  JWT:
    Authority: http://ms.users.api:80
Communication:
  EventBus:
    HostName: ms.rabbitmq.bus
  External:
    AttendanceApiUrl: http://ms.attendances.api:80
    UsersApiUrl: http://ms.users.api:80
```

**`config-repo/dev/ms-attendances.yml`**:
```yaml
Authentication:
  JWT:
    Authority: http://ms.users.api:80
ConnectionStrings:
  MongoDB: mongodb://ms.mongo.attendances.db:27017
  AttendanceDB: DbHistoricalAttendance
  AttendanceCollection: Attendances
Communication:
  EventBus:
    HostName: ms.rabbitmq.bus
```

**`config-repo/dev/ms-gateway.yml`**:
```yaml
Authentication:
  JWT:
    Authority: http://ms.users.api:80
```

**`config-repo/dev/ms-assistant.yml`**:
```yaml
Authentication:
  JWT:
    Authority: http://ms.users.api:80
Communication:
  External:
    AttendanceApiUrl: http://ms.attendances.api:80
    EmployeeApiUrl: http://ms.employees.api:80
Assistant:
  MaxToolRounds: 5
Anthropic:
  Model: claude-opus-5-5
  Effort: low
  MaxTokens: 4096
  TimeoutSeconds: 60
```

---

**`config-repo/qs/`**, **`config-repo/pre-production/`**, **`config-repo/production/`** — same five files per folder, with placeholder hostnames for future real environments:

```yaml
# Example: qs/ms-users.yml
# TODO: replace placeholder hostnames when migrating to external repo
DatabaseSettings:
  Hostname: cassandra-qs.internal    # pre-production → cassandra-preprod.internal
  Port: "9042"
  Keyspace: kusers
Authentication:
  JWT:
    Issuer: ms.users
    PrivateKeyPath: /keys/jwt-signing.pem
    AccessTokenMinutes: 15
  Session:
    IdleDays: 7
    AbsoluteDays: 30
```

```yaml
# Example: qs/ms-employees.yml
Authentication:
  JWT:
    Authority: http://ms-users-qs.internal
Communication:
  EventBus:
    HostName: rabbitmq-qs.internal
  External:
    AttendanceApiUrl: http://ms-attendances-qs.internal
    UsersApiUrl: http://ms-users-qs.internal
```

> **BR-05 — secrets that stay in env vars:** `ConnectionStrings:EmployeeDB` (contains SA password), `Anthropic:ApiKey`, the private key file on the `users_keys` volume. These are never added to config-repo files.

---

## 5. Inter-service impact

| Service | Change | Mechanism |
|---------|--------|-----------|
| ms.users | Reads start-up config from config server | Steeltoe config client (HTTP to `ms.config.server:8888`) |
| ms.employees | Same | Same |
| ms.attendances | Same | Same |
| ms.gateway | Same | Same |
| ms.assistant | Same | Same |
| ms.config.server | **New** — serves YAML files from `ms.config/config-repo/` | Spring Cloud Config Server REST API |

The call from each service to the config server is an internal HTTP GET at start-up only; no ongoing traffic.

---

## 6. Configuration & dependencies

### New config keys added to `appsettings.json` in each service

```json
{
  "spring": {
    "application": {
      "name": "ms-users"
    },
    "cloud": {
      "config": {
        "uri": "http://localhost:8888",
        "env": "dev",
        "failFast": false,
        "label": "main"
      }
    }
  }
}
```

| Key | Meaning |
|-----|---------|
| `spring:application:name` | Identifies this service to the config server (`ms-users`, `ms-employees`, …) |
| `spring:cloud:config:uri` | Config server base URL; overridden per environment via env var |
| `spring:cloud:config:env` | Active profile (`dev`, `qs`, `pre-production`, `production`); matches YAML file suffix |
| `spring:cloud:config:failFast` | `false` → log WARNING and continue on unavailable server (BR-03) |
| `spring:cloud:config:label` | Git label (unused with native backend, included for future git backend compatibility) |

### `docker-compose.yml` additions

```yaml
ms.config.server:
  image: hyness/spring-cloud-config-server
```

### `docker-compose.override.yml` additions

```yaml
ms.config.server:
  container_name: ms.config.server
  volumes:
    - ./ms.config/config-repo:/config
  environment:
    SPRING_PROFILES_ACTIVE: native
    SPRING_CLOUD_CONFIG_SERVER_NATIVE_SEARCH_LOCATIONS: "file:/config,file:/config/{profile}"
  ports:
    - "8888:8888"
  healthcheck:
    test: ["CMD-SHELL", "wget -qO- http://localhost:8888/actuator/health | grep -q UP || exit 1"]
    interval: 10s
    timeout: 5s
    retries: 12
```

Each .NET service override gains:

```yaml
  environment:
    - "spring:cloud:config:uri=http://ms.config.server:8888"
    - "spring:cloud:config:env=dev"
  depends_on:
    ms.config.server:
      condition: service_healthy
```

### New package (⚠️ team decision required)

| Package | Purpose | Applies to |
|---------|---------|------------|
| ⚠️ `Steeltoe.Configuration.ConfigServer` | .NET config client for Spring Cloud Config Server | All 5 `.api` projects |

Add to `Directory.Packages.props`; each `.api` `.csproj` adds `<PackageReference Include="Steeltoe.Configuration.ConfigServer" />` without a version attribute.

### DI registration

No new DI registrations. `AddConfigServer()` is a configuration provider call, not a service registration.

```csharp
// In Program.cs, BEFORE builder.Build()
builder.Configuration.AddConfigServer();
```

---

## 7. Security

- No new authentication or authorization surface. The config server is accessible only within the Docker network; it has no port exposed to the internet in production (the `ports` mapping in the override is for local dev only).
- BR-05 is enforced by convention: config-repo YAML files must never contain passwords, signing keys or API keys. This is validated by AC-08 (manual review of config files).
- The private-key PEM file for JWT signing continues to live in the `users_keys` Docker volume, not in any config file.

---

## 8. Error handling & logging

| Scenario | Steeltoe behaviour | Log level | AC |
|----------|-------------------|-----------|-----|
| Config server unreachable at start-up | `FailFast=false` → catches exception, continues with local `appsettings.json` values | WARNING (Steeltoe emits) | AC-02 |
| Config server reachable but no profile found for this app+env | Returns empty set, service merges zero values, local defaults apply | WARNING (Steeltoe emits) | AC-03 |
| Config file has YAML syntax error | Config server fails to parse → returns HTTP 500 → Steeltoe logs and falls back | WARNING | AC-05 |
| Normal start-up with valid profile | Config values override local defaults silently | — | AC-01 |

No try/catch code needs to be added to `Program.cs`; the behaviour is entirely controlled by `failFast: false` in the Steeltoe options.

---

## 9. Traceability

| AC | Components | Test level |
|----|------------|------------|
| AC-01 — service reads config from server | `appsettings.json` + `Program.cs` + `ms.config/config-repo/{app}-dev.yml` | Unit test: verify `IConfiguration` resolves a value that exists only in the config file (mock `IConfigurationRoot`) |
| AC-02 — server unreachable → WARNING + local defaults | `Program.cs` `AddConfigServer()` with `failFast:false` | Unit test: mock config provider throws → no exception thrown, logger receives WARNING |
| AC-03 — no profile → WARNING + local defaults | Same | Unit test: mock config provider returns empty → service starts, warning logged |
| AC-04 — updated value visible after restart | Config file + docker-compose restart | Manual / E2E |
| AC-05 — syntax error → server fails | YAML file + config server startup | Manual: break a YAML file, observe server 500 |
| AC-06 — new service onboarded | `ms.config/config-repo/` + service `appsettings.json` | Manual: add new files, start service, verify value resolved |
| AC-07 — TODO note present | `ms.config/README.md` | Unit test: test reads the README and asserts the TODO string is present (or manual review) |
| AC-08 — no secrets in config files | `ms.config/config-repo/*.yml` | Unit test or grep: scan all YAML files for known secret patterns (password, apikey, private) |

---

## 10. Risks, trade-offs & decisions

- **D-01** — **Spring Cloud Config Server image chosen:** `hyness/spring-cloud-config-server` over `springcommunity/config-server`. The `hyness` image is a minimal wrapper with no extra dependencies and is fully configurable via environment variables, reducing the Docker layer size. It is compatible with the same Spring Cloud Config REST protocol that Steeltoe consumes. Alternative: a custom Spring Boot build — rejected because it adds a build step and a Java toolchain dependency.

- **D-02** — **Native filesystem backend with per-environment folders:** config files are organised in one folder per environment (`dev/`, `qs/`, `pre-production/`, `production/`), each containing one YAML file per service. The `{profile}` placeholder in `searchLocations` lets the server resolve the correct folder at request time. This layout makes it immediately clear which settings belong to which environment and mirrors how a git-backed server would organise branches or folders in an external repository. A git backend is the standard production pattern and is marked as a TODO in `ms.config/README.md`.

- **D-03** — **`failFast: false` for all services:** services continue with local defaults when the config server is absent. Steeltoe emits WARNING-level log entries automatically in this path. No custom exception handling is needed. If the team later decides that a service must not start without the config server, this flag per service can be changed to `true` without modifying any C# code.

- **D-04** — **Config precedence:** Steeltoe's `AddConfigServer()` is added last in the configuration pipeline (`builder.Configuration.AddConfigServer()`), which makes config-server values override `appsettings.json` and `appsettings.{Env}.json`. Environment variables injected by docker-compose still win over config-server values because .NET's env-var provider is added after `AddConfigServer()` by the default host builder. This means secrets in env vars are never overridden by the config server.

- **D-05** — **Steeltoe 4.x required:** `.NET 10` demands Steeltoe 4.x. Exact patch version to be pinned after verifying latest stable release on NuGet; this is the ⚠️ team-decision item flagged above.
