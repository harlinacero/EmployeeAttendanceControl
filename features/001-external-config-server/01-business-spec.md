# 001 External Config Server — Business Specification

> Status: Approved (2026-11-28)
> Owning service: solution-wide
> Author / requested by: harlinacero

## 1. Summary

Centralise all service settings in a dedicated configuration server so that environment-specific values (dev, QS, pre-production, production) can be managed and updated independently of the service images. Each microservice reads its configuration from this server at start-up instead of from local files.

## 2. Business goal / problem

Today every service bundles its own `appsettings.json` and receives environment values through `docker-compose` overrides. Changing a connection string, a port or a feature flag requires editing multiple files scattered across different service folders, and there is no single place to audit what configuration is in use for a given environment. With a central config server:

- An operator sees all service settings for every environment in one place.
- Changing a value no longer requires touching or rebuilding a service image.
- Promoting settings from one environment to the next becomes an explicit, traceable step.

## 3. Actors

| Actor | Description | Role / permission |
|-------|-------------|-------------------|
| Microservice | ms.users, ms.employees, ms.attendances, ms.gateway, ms.assistant | Reads its own configuration at start-up |
| Operator | Developer or DevOps engineer managing the deployment | Writes and reviews configuration files for each environment |

## 4. User stories

- **US-01** — As an **operator**, I want all microservices to read their settings from a central configuration server so that I can manage environment values in one place without rebuilding images.
- **US-02** — As an **operator**, I want environment-specific configuration profiles (dev, QS, pre-production, production) so that each environment receives the correct settings automatically.
- **US-03** — As a **microservice**, I want to retrieve my settings from the config server when I start up so that I do not need to carry environment-specific values in my own container image.

## 5. Business rules

- **BR-01** — Each microservice must read its settings from the config server on start-up. It must not rely solely on local `appsettings.json` for environment-specific values.
- **BR-02** — The config server must provide a separate configuration profile for each recognised environment: `dev`, `qs`, `pre-production`, `production`.
- **BR-03** — If the config server is unreachable when a service starts, the service must log a `WARNING` noting the config server is unavailable and continue starting up with its local default values. The system must not fail silently: the warning must be visible in the service logs.
- **BR-04** — The config server configuration files live in a new project within this repository. A TODO note marks the intent to migrate those files to an external repository in the future.
- **BR-05** — Credentials and secrets (passwords, signing keys) must never be stored in plain text in the config server files; they continue to be injected via environment variables or secrets volumes as today.

## 6. Use cases

### UC-01 — Service reads configuration on start-up (US-01, US-03)

- **Actor:** Microservice
- **Preconditions:** The config server is running. The service knows the config server address and its own application name.
- **Main flow:**
  1. The service starts.
  2. The service contacts the config server, identifying itself by application name and the active environment profile.
  3. The config server returns the matching configuration set for that application and profile.
  4. The service merges the received values with any local defaults.
  5. The service continues start-up with the resolved settings.
- **Alternative flows:**
  - **A1** (at step 3) — The config server has no entry for that application name: it returns an empty set, the service continues with local defaults.
- **Exception flows:**
  - **E1** (at step 2) — The config server is unreachable or returns an error: the service logs a `WARNING` and continues start-up using its local default values.
- **Postconditions (success):** The service is running with settings sourced from the config server. **Postconditions (E1):** The service is running with local defaults; the service log contains a WARNING about the unreachable config server.

---

### UC-02 — Operator updates a configuration value (US-02)

- **Actor:** Operator
- **Preconditions:** The operator has access to the config server project files.
- **Main flow:**
  1. The operator edits the relevant environment profile file in the config server project (e.g. the `qs` profile for a service).
  2. The operator commits the change and redeploys the config server.
  3. The affected service is restarted.
  4. On restart the service reads the updated value from the config server.
- **Alternative flows:**
  - **A1** (at step 2) — Only the config server files change; the service image is unchanged and only the service container needs to restart.
- **Exception flows:**
  - **E1** (at step 2) — The new config file contains a syntax error: the config server fails to load it and returns an error at step 3 of UC-01; the service does not start (BR-03 applies).
- **Postconditions (success):** The service is running with the updated value. **Postconditions (failure):** The config server or the service reports the problem; the previous deployment continues to run if it was already up.

---

### UC-03 — New service is onboarded to the config server (US-01)

- **Actor:** Operator
- **Preconditions:** A new microservice exists. The config server is running.
- **Main flow:**
  1. The operator adds configuration profile files for the new service to the config server project (one per environment: dev, QS, pre-production, production).
  2. The operator configures the new service to contact the config server on start-up with the correct application name.
  3. The new service starts and reads its settings from the config server (UC-01 applies).
- **Exception flows:**
  - **E1** (at step 2) — The new service's application name does not match the filename convention used in the config server: the config server returns an empty set; the service starts with local defaults only.
- **Postconditions:** The new service reads its settings from the config server for all environments.

## 7. Acceptance criteria

- **AC-01** (UC-01 main) — *Given* the config server is running and holds a profile for a service, *When* the service starts with that environment active, *Then* the service resolves the value provided by the config server.
- **AC-02** (UC-01 E1, BR-03) — *Given* the config server is unreachable, *When* a service starts, *Then* the service starts successfully using its local default values and its log contains a WARNING message indicating the config server was unavailable.
- **AC-03** (UC-01 A1, BR-03) — *Given* the config server holds no profile for a service's application name, *When* the service starts, *Then* the service starts successfully using its local default values and its log contains a WARNING noting that no profile was found.
- **AC-04** (UC-02 main) — *Given* a config value is updated in the config server project, *When* the config server is redeployed and the service restarted, *Then* the service receives the new value.
- **AC-05** (UC-02 E1) — *Given* a config file in the config server project contains a syntax error, *When* the config server is started, *Then* the config server fails to serve that profile and reports the error.
- **AC-06** (UC-03 main) — *Given* profile files for a new service exist in the config server project, *When* the new service starts with the config server address configured, *Then* the new service reads its settings from the config server.
- **AC-07** (BR-04) — *Given* the implementation is complete, *When* a developer reads the config server project, *Then* there is a TODO note indicating the intent to move config files to an external repository.
- **AC-08** (BR-05) — *Given* the config server project files are reviewed, *When* looking for plain-text passwords, signing keys or connection-string passwords, *Then* none are found; secrets are injected by other means.

### Flow coverage

| Flow | AC |
|------|----|
| UC-01 main | AC-01 |
| UC-01 A1 (no profile) | AC-03 |
| UC-01 E1 (server unreachable) | AC-02 |
| UC-02 main | AC-04 |
| UC-02 E1 | AC-05 |
| UC-03 main | AC-06 |
| BR-04 | AC-07 |
| BR-05 | AC-08 |

## 8. Out of scope

- Dynamic/hot-reload of configuration without restarting a service (services refresh settings on restart only).
- Authentication between services and the config server (not required for this demo).
- Encryption of config values at rest in the config server files (covered by BR-05 — secrets are excluded, not encrypted).
- Automatic promotion of config values across environments (manual step by the operator).
- Migration of the config files to an external git repository (marked as TODO; deferred to a follow-up).

## 9. Glossary (new terms only)

- **Config server** — a dedicated service that stores and serves configuration for other services, keyed by application name and environment profile.
- **Profile** — an environment-specific configuration set (dev, QS, pre-production, production) served by the config server.
- **Application name** — the identifier a service uses to request its config from the server (matches the config file naming convention).

## 10. Assumptions & open questions

- [x] Q-01 — Which Steeltoe mechanism will be used? Assumed: `Steeltoe.Extensions.Configuration.ConfigServer` client on each service, with a compatible config server (details deferred to stage 2).
- [x] Q-02 — What environments are needed? Confirmed by user: `dev`, `qs`, `pre-production`, `production`.
- [x] Q-03 — Config server unreachable: service logs a WARNING and continues with local defaults (does not abort). No profile found on a healthy server: same behaviour — fall back to local defaults. Both flows are "warn and continue".
- [x] Q-04 — The config server is a Spring Cloud Config Server running as a Docker container (official image). The "new project" is a folder `ms.config/` in this repository containing the config files and Docker setup; it is not a .NET project and has no `.csproj`. A TODO marks the intent to move the config files to a dedicated external git repository in the future.
