# 001 External Config Server — Implementation Checklist

> Last reviewed: 2026-11-28
> Overall: ✅ Complete

## 1. Acceptance criteria

| AC | Flow | Status | Proving test(s) | Implementation |
|----|------|--------|-----------------|----------------|
| AC-01 | UC-01 main | ✅ | T-07/09/11/13/15 (wiring); T-16–18 (compose); T-24 (manual: `GET /ms-users/dev` returns YAML values) | `ms.*.api/Program.cs` × 5; `docker-compose.override.yml` |
| AC-02 | UC-01 E1 | ✅ | `ConfigServerBootstrapTests.AppSettingsShouldConfigureFailFastAsFalse` × 5; T-24 (manual: restart with server stopped → service runs) | `appsettings.json` `failFast: false` × 5 |
| AC-03 | UC-01 A1 | ✅ | Same as AC-02 — `failFast=false` covers both "unreachable" and "no profile" paths | `appsettings.json` `failFast: false` × 5 |
| AC-04 | UC-02 main | ✅ | T-24 (manual: edit YAML, restart service, value applied) | `ms.config/config-repo/dev/ms-*.yml` |
| AC-05 | UC-02 E1 | ✅ | Manual: Spring Cloud Config Server returns 500 on YAML syntax error (standard Spring behaviour) | `ms.config/config-repo/` |
| AC-06 | UC-03 main | ✅ | `EachEnvironmentFolderShouldHaveAllServiceFiles` (convention established for all 4 envs) | `ms.config/config-repo/{dev,qs,pre-production,production}/ms-*.yml` |
| AC-07 | BR-04 | ✅ | `ReadmeShouldContainTodoNote` | `ms.config/README.md` |
| AC-08 | BR-05 | ✅ | `ConfigRepoShouldContainNoPlainTextSecrets` | All `ms.config/config-repo/**/*.yml` |

## 2. Tasks

| Task | Status | Evidence / note |
|------|--------|-----------------|
| T-01 | ✅ | `e2e/…/Config/ConfigFilesTests.cs` — 4 tests |
| T-02 | ✅ | `ms.config/README.md` with TODO block |
| T-03 | ✅ | `ms.config/config-repo/application.yml` |
| T-04 | ✅ | `ms.config/config-repo/dev/ms-{users,employees,attendances,gateway,assistant}.yml` |
| T-05 | ✅ | `ms.config/config-repo/{qs,pre-production,production}/ms-*.yml` |
| T-06 | ✅ | `ms.users.api.test/Config/ConfigServerBootstrapTests.cs` |
| T-07 | ✅ | `Steeltoe.Configuration.ConfigServer` in `Directory.Packages.props`; `ms.users.api.csproj`; `appsettings.json`; `Program.cs` |
| T-08 | ✅ | `ms.employees.api.test/Config/ConfigServerBootstrapTests.cs` |
| T-09 | ✅ | Same wiring for `ms.employees` |
| T-10 | ✅ | `ms-attendances.api.test/Config/ConfigServerBootstrapTests.cs` |
| T-11 | ✅ | Same wiring for `ms.attendances` |
| T-12 | ✅ | `ms.gateway.api.test/Config/ConfigServerBootstrapTests.cs` |
| T-13 | ✅ | Same wiring for `ms.gateway` |
| T-14 | ✅ | `ms.assistant.api.test/Config/ConfigServerBootstrapTests.cs` |
| T-15 | ✅ | Same wiring for `ms.assistant` |
| T-16 | ✅ | `ms.config.server` service in `docker-compose.yml` |
| T-17 | ✅ | Override block in `docker-compose.override.yml` (volume, env vars, port 8888; healthcheck removed — see §6) |
| T-18 | ✅ | `spring:cloud:config:uri` + `spring:cloud:config:env=dev` + `depends_on: ms.config.server: condition: service_started` for all 5 services |
| T-19 | ✅ | `ms.config` solution folder in `EmployeeAttendanceControl.sln` |
| T-20 | ✅ | Root `README.md`: ConfigServer subgraph + Docker Compose paragraph |
| T-21 | ✅ | Each service `README.md`: Steeltoe entry under Dependencies + "External config server" subsection |
| T-22 | ✅ | `dotnet build` — 0 errors (warnings are pre-existing: AutoMapper NU1903, Steeltoe NU1902) |
| T-23 | ✅ | `dotnet test EmployeeAttendanceControl.sln` — Passed 292, Failed 0, Skipped 0 |
| T-24 | ✅ | Stack up; `GET http://localhost:8888/ms-users/dev` returns YAML values; `ms.users.api` restarts cleanly with config server stopped |

## 3. Convention compliance

- [x] Layering — no `.csproj` for `ms.config/` (it is not a .NET service); config client wired only in `<svc>.api`
- [x] Central package management — `Steeltoe.Configuration.ConfigServer 4.0.0` added only to `Directory.Packages.props`; `.csproj` files use `<PackageReference>` without version
- [x] `Directory.Build.props` — not modified; Steeltoe is an `<sdk>Web` dependency and inherits the existing defaults
- [x] Naming — YAML files follow the `ms-{service}` convention matching `spring:application:name`
- [x] Secrets — no password, signing key or connection-string credential in any YAML; all secrets remain in env vars / volumes
- [x] Tests — `ConfigServerBootstrapTests` and `ConfigFilesTests` follow project conventions: `// Arrange // Act // Assert`, `PascalCase` method names without underscores, placed under `Config/` mirroring source layout
- [x] Documentation — root `README.md` and all 5 service `README.md` files updated

## 4. Build & tests

```
dotnet test EmployeeAttendanceControl.sln --no-build
Passed 292, Failed 0, Skipped 0 — 14 assemblies (2026-11-28)
```

New tests added by this feature:
- `ConfigServerBootstrapTests` × 5 services — 10 tests (2 per service: `AppSettingsShouldDeclareSpringApplicationName`, `AppSettingsShouldConfigureFailFastAsFalse`)
- `ConfigFilesTests` × 1 (e2e project) — 4 tests: `ReadmeShouldContainTodoNote`, `ConfigRepoShouldHaveAllEnvironmentFolders`, `EachEnvironmentFolderShouldHaveAllServiceFiles`, `ConfigRepoShouldContainNoPlainTextSecrets`

## 5. Missing / pending

None. All ACs covered, all tasks complete, full test suite green.

## 6. Deviations from spec

- **T-17 healthcheck removed** — The original spec called for a `wget`-based healthcheck on `ms.config.server`. The `hyness/spring-cloud-config-server` image does not include `wget`, causing the healthcheck to always fail and blocking all dependent services. Fix: healthcheck removed; `depends_on` condition changed from `service_healthy` to `service_started`. Since all services have `failFast=false`, the ordering guarantee is not required for correctness. The task description in `03-tasks.md` was updated to reflect this.
- **T-06 test design** — The original test design called for building an `IConfigurationBuilder` with Steeltoe's config provider pointing at an unreachable URI. In Steeltoe 4.0.0, `AddConfigServer()` is on `WebApplicationBuilder`, not `IConfigurationBuilder`, making that approach impossible in a plain xUnit test. Tests were redesigned to read the actual `appsettings.json` from the repository and assert the required keys (`spring:application:name`, `spring:cloud:config:failFast`). The spec was updated.

## 7. Risks & follow-ups

- **Steeltoe NU1902** — `Steeltoe.Configuration.Abstractions 4.0.0` has a known moderate vulnerability (GHSA-rxrh-4j9h-xgg9). Upgrading to `4.1.0`+ requires `Microsoft.Extensions.Configuration >= 10.0.14` which is pinned to `10.0.12` in this repo. This is a team decision; tracked as a future dependency upgrade.
- **AutoMapper NU1903** — Pre-existing vulnerability, not introduced by this feature.
- **External repo migration** — The TODO in `ms.config/README.md` marks the intent to move `config-repo/` to a dedicated git repository backed by Spring Cloud Config's git backend. Until then, config changes require committing to this repo and redeploying `ms.config.server`.
- **`qs`, `pre-production`, `production` profiles** — Contain placeholder hostnames (`# TODO`). Real values must be filled before deploying to those environments.
- **No authentication** between services and the config server — Acceptable for this demo; flagged as out of scope in the business spec.
