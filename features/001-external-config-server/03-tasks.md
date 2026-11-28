# 001 External Config Server — Tasks (TDD)

> Status: Approved (2026-11-28)
> Based on: `02-technical-spec.md` (Approved 2026-11-28)

Legend: `[TEST]` write a failing test (red) · `[IMPL]` make it pass (green) · `[SETUP]` config/infra/docs with no code-level test

---

## Group 1 — AC-07 & AC-08: config-repo content guardrails

These tests run without the stack. They go in the e2e project under a new `Config/` folder and are **not** tagged with `[Collection(E2ECollection.Name)]` so they run in the regular `dotnet test` suite.

- [x] **T-01** `[TEST]` `e2e/EmployeeAttendanceControl.e2e.test/Config/ConfigFilesTests.cs` →
  - `ReadmeShouldContainTodoNote` — walks up from `AppContext.BaseDirectory` to find the solution root; asserts `ms.config/README.md` exists and contains the string `TODO`  (AC-07)
  - `ConfigRepoShouldContainNoPlainTextSecrets` — enumerates all `*.yml` files under `ms.config/config-repo/`; for each file asserts it does NOT match patterns `password`, `apikey`, `api_key`, `secret`, `PrivateKey` (case-insensitive) in a value position (AC-08)
  - `ConfigRepoShouldHaveAllEnvironmentFolders` — asserts `dev/`, `qs/`, `pre-production/`, `production/` all exist
  - `EachEnvironmentFolderShouldHaveAllServiceFiles` — for each env folder asserts all five files exist: `ms-users.yml`, `ms-employees.yml`, `ms-attendances.yml`, `ms-gateway.yml`, `ms-assistant.yml`

- [x] **T-02** `[IMPL]` Create `ms.config/README.md` with the `# TODO` block explaining the external-repo migration intent (makes `ReadmeShouldContainTodoNote` green)

- [x] **T-03** `[IMPL]` Create `ms.config/config-repo/application.yml` with shared `AllowedHosts` and `Logging` defaults

- [x] **T-04** `[IMPL]` Create `ms.config/config-repo/dev/` with five service YAML files, full non-secret settings as per tech spec §4

- [x] **T-05** `[IMPL]` Create `ms.config/config-repo/qs/`, `pre-production/`, `production/` — same five files each with placeholder hostnames and `# TODO` comments (makes `ConfigRepoShouldHaveAllEnvironmentFolders` and `EachEnvironmentFolderShouldHaveAllServiceFiles` green)

---

## Group 2 — AC-02 & AC-03: failFast=false — service does not crash when config server is absent

One test per service, all in the service's existing `api.test` project. The test builds an `IConfiguration` backed by Steeltoe's config provider pointing at an unreachable URI (`http://localhost:1`) with `failFast=false` and asserts no exception is thrown. The test goes **red** immediately (compile error or test fail) before `AddConfigServer()` is added to `Program.cs` and the package is wired.

- [x] **T-06** `[TEST]` `ms.users/ms.users.test/ms.users.api.test/Config/ConfigServerBootstrapTests.cs` →
  `AppSettingsShouldDeclareSpringApplicationName` + `AppSettingsShouldConfigureFailFastAsFalse` (redesigned from original: Steeltoe 4.0.0 `AddConfigServer()` is on `WebApplicationBuilder`, not `IConfigurationBuilder`; tests now read the actual `appsettings.json` from the repo root) — builds `ConfigurationBuilder` with in-memory spring settings (`uri=http://localhost:1`, `failFast=false`) + `.AddConfigServer()`, calls `.Build()`, asserts no exception (AC-02, AC-03)

- [x] **T-07** `[IMPL]` Add `Steeltoe.Configuration.ConfigServer 4.0.0` to `Directory.Packages.props`; add `<PackageReference>` to `ms.users/ms.users.api/ms.users.api.csproj`; add `spring` block to `ms.users/ms.users.api/appsettings.json`; add `using Steeltoe.Configuration.ConfigServer` + `builder.AddConfigServer()` to `ms.users/ms.users.api/Program.cs` (makes T-06 green)

- [x] **T-08** `[TEST]` `ms.employees/ms.employees.test/ms.employees.api.test/Config/ConfigServerBootstrapTests.cs` → same test, app name `ms-employees` (AC-02, AC-03)

- [x] **T-09** `[IMPL]` Add `<PackageReference>` to `ms.employees/ms.employees.api/ms.employees.api.csproj`; `spring` block to `ms.employees/ms.employees.api/appsettings.json`; `AddConfigServer()` to `ms.employees/ms.employees.api/Program.cs` (makes T-08 green)

- [x] **T-10** `[TEST]` `ms.attendances/ms-attendances.test/ms-attendances.api.test/Config/ConfigServerBootstrapTests.cs` → same test, app name `ms-attendances` (AC-02, AC-03)

- [x] **T-11** `[IMPL]` Same changes for `ms.attendances` (makes T-10 green)

- [x] **T-12** `[TEST]` `ms.gateway/ms.gateway.test/ms.gateway.api.test/Config/ConfigServerBootstrapTests.cs` → same test, app name `ms-gateway` (AC-02, AC-03)

- [x] **T-13** `[IMPL]` Same changes for `ms.gateway` (makes T-12 green)

- [x] **T-14** `[TEST]` `ms.assistant/ms.assistant.test/ms.assistant.api.test/Config/ConfigServerBootstrapTests.cs` → same test, app name `ms-assistant` (AC-02, AC-03)

- [x] **T-15** `[IMPL]` Same changes for `ms.assistant` (makes T-14 green)

---

## Group 3 — Docker Compose integration (AC-01, AC-04, AC-06)

No unit tests exist for compose changes; these are verified manually by running `docker compose up -d --build` and observing service logs.

- [x] **T-16** `[SETUP]` Add `ms.config.server` to `docker-compose.yml` (image: `hyness/spring-cloud-config-server`)

- [x] **T-17** `[SETUP]` Add `ms.config.server` service override to `docker-compose.override.yml` (volume `./ms.config/config-repo:/config`, env vars `SPRING_PROFILES_ACTIVE=native` and `SPRING_CLOUD_CONFIG_SERVER_NATIVE_SEARCH_LOCATIONS=file:/config,file:/config/{profile}`, port `8888:8888`, healthcheck with `wget actuator/health`)

- [x] **T-18** `[SETUP]` Add to each of the five service overrides in `docker-compose.override.yml`:
  - `spring:cloud:config:uri=http://ms.config.server:8888` env var
  - `spring:cloud:config:env=dev` env var
  - `depends_on: ms.config.server: condition: service_healthy`

---

## Group 4 — Solution & documentation

- [x] **T-19** `[SETUP]` Add `ms.config` solution folder to `EmployeeAttendanceControl.sln`; no `.csproj` to add (folder is documentation/config only). Add the five new test classes' project (`ms.users.api.test`, `ms.employees.api.test`, `ms-attendances.api.test`, `ms.gateway.api.test`, `ms.assistant.api.test`) already exist — no new project needed.

- [x] **T-20** `[SETUP]` Update `README.md` (root): add `ms.config.server` to the architecture diagram and service table; add a "Configuration server" section explaining the `ms.config/config-repo/` layout and the TODO for external repo migration

- [x] **T-21** `[SETUP]` Update each service's `README.md`: add a "Configuration source" note under "Dependencies" stating the service reads non-secret settings from the config server on start-up

---

## Final verification

- [x] **T-22** Build solution: `dotnet build EmployeeAttendanceControl.sln` — must produce 0 errors, 0 warnings related to this change

- [x] **T-23** Run test suite: `dotnet test EmployeeAttendanceControl.sln` — all existing tests pass, new `ConfigServerBootstrapTests` and `ConfigFilesTests` pass

- [x] **T-24** Manual stack verification: `docker compose up -d --build`
  - `ms.config.server` reaches healthy state
  - Each service log shows no Steeltoe config error (AC-01: values from `dev/ms-*.yml` are applied)
  - Stop `ms.config.server` container, restart one service → log shows WARNING about config server unavailability, service continues (AC-02)

---

## AC coverage

| AC | Test tasks | Manual |
|----|------------|--------|
| AC-01 — service reads config from server | T-07, T-09, T-11, T-13, T-15 (wiring); T-16–T-18 (compose) | T-24 |
| AC-02 — server unreachable → WARNING + local defaults | T-06, T-08, T-10, T-12, T-14 | T-24 |
| AC-03 — no profile → WARNING + local defaults | T-06, T-08, T-10, T-12, T-14 (failFast=false covers both paths) | T-24 |
| AC-04 — updated value visible after restart | — | T-24 (update a YAML, restart a service) |
| AC-05 — syntax error → server fails | — | Manual: break a YAML, observe server 500 |
| AC-06 — new service onboarded | T-04–T-05 (file convention established) | Manual: add files, start new service |
| AC-07 — TODO note in README | T-01, T-02 | — |
| AC-08 — no secrets in config files | T-01, T-03–T-05 | — |

---

## Implementation notes

(Deviations from the plan discovered while implementing.)
