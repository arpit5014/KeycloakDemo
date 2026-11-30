# KeycloakDemo

A complete local demonstration of centralized sign-in and group-based authorization with ASP.NET Core and Keycloak. The sample has separate student, teacher, and admin dashboards, sign-in and sign-out, an account claims page, and a ready-to-import Keycloak realm.

## Requirements

- .NET 10 SDK
- Docker Desktop with Docker Compose
- An internet connection the first time Keycloak's container image is downloaded

## Start the demo

Open a terminal in the folder containing this README and start Keycloak:

```powershell
docker compose up -d
```

Wait until the Keycloak container is ready (usually about a minute):

```powershell
docker compose logs -f keycloak
```

When startup finishes, press `Ctrl+C` to exit the log view. Run the web app in a second terminal:

```powershell
$env:Keycloak__ClientSecret = "dev-college-app-secret"
dotnet run --project .\KeycloakDemo\KeycloakDemo.csproj
```

Open [http://localhost:5198](http://localhost:5198). Keycloak's admin console is at [http://localhost:8080](http://localhost:8080) (development admin login: `admin` / `admin`). The `college-realm` is imported automatically on first start.

### Demo accounts

| Role | Username | Password |
|---|---|---|
| Student | `student` | `Student123!` |
| Teacher | `teacher` | `Teacher123!` |
| Admin | `admin-user` | `Admin123!` |

These accounts, the Keycloak admin account, and the client secret are for local practice only. Do not use these development credentials on a public server. If you want to reset the realm, stop the container and remove its local data (this sample does not persist Keycloak data by default), then start it again.

## How authorization works

- Keycloak signs users in using OpenID Connect Authorization Code Flow.
- The ASP.NET Core app keeps the signed-in session in an HTTP-only cookie.
- Keycloak adds the user's group paths to the `groups` claim.
- The app's `StudentOnly`, `TeacherOnly`, and `AdminOnly` policies protect the matching routes on the server.
- `/claims` displays the claims returned for the signed-in session; `/health` returns a simple health response.

## Routes

| Route | Purpose |
|---|---|
| `/` | Public landing page |
| `/login` | Sign in through Keycloak |
| `/profile` | Send the signed-in user to their group dashboard |
| `/student-dashboard` | Students group only |
| `/teacher-dashboard` | Teachers group only |
| `/admin-dashboard` | Admins group only |
| `/claims` | View the current user's claims |
| `/logout` | Sign out of the app and Keycloak |
| `/health` | Health response |

## Configuration

The defaults are in `KeycloakDemo/appsettings.json`. The client secret is intentionally supplied through the environment rather than stored in appsettings. When using another Keycloak server, set `Keycloak__Authority`, `Keycloak__ClientId`, and `Keycloak__ClientSecret`, then configure the client's redirect URI to match the app address plus `/signin-oidc`. For non-development deployments, use HTTPS, a strong secret from a secret store, and production-grade Keycloak storage and administration settings. The bundled Docker Compose file uses Keycloak's development mode and is only intended for local learning.

## Stop Keycloak

```powershell
docker compose down
```
