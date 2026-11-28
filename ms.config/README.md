# ms.config — External Configuration Server

Spring Cloud Config Server for the EmployeeAttendanceControl stack.
Runs as a Docker container (`hyness/spring-cloud-config-server`) with a native filesystem backend
pointing at `config-repo/`.

## Structure

```
config-repo/
├── application.yml          # Shared defaults for ALL services and ALL environments
├── dev/                     # Development environment
│   ├── ms-users.yml
│   ├── ms-employees.yml
│   ├── ms-attendances.yml
│   ├── ms-gateway.yml
│   └── ms-assistant.yml
├── qs/                      # QS environment
├── pre-production/          # Pre-production environment
└── production/              # Production environment
```

The server resolves `{profile}` in `searchLocations` at request time, so each service fetches
the matching folder for its active environment.

## Rules

- **Never** store passwords, API keys or private keys in any YAML file.
  Those remain in Docker secrets or environment variables.
- Each new service gets one YAML file per environment folder.
- The `spring:application:name` in the service's `appsettings.json` must match the YAML file name
  without the `.yml` extension (e.g. `ms-users` → `ms-users.yml`).

## Running locally

The config server starts automatically with `docker compose up -d --build`.
It binds to port `8888` on the host.

## TODO

Migrate `config-repo/` to a dedicated external git repository and switch the config server
to a git backend (`spring.cloud.config.server.git.uri`). This keeps configuration history,
enables branch-per-environment strategies, and removes the need to redeploy the config server
container on every config change.
