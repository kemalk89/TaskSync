![build project](https://github.com/kemalk89/TaskSync/actions/workflows/dotnet.yml/badge.svg)
[![Quality Gate Status](https://sonarcloud.io/api/project_badges/measure?project=kemalk89_TaskSync&metric=alert_status)](https://sonarcloud.io/summary/new_code?id=kemalk89_TaskSync)
[![Coverage](https://sonarcloud.io/api/project_badges/measure?project=kemalk89_TaskSync&metric=coverage)](https://sonarcloud.io/summary/new_code?id=kemalk89_TaskSync)

---

<h1 align="center">
    <img src="https://raw.githubusercontent.com/kemalk89/TaskSync-Frontend/refs/heads/main/apps/web/public/images/logo.svg" width="84" height="84" /> 
    <br> 
    TaskSync
</h1>

A lightweight task management solution for software development teams. 
This repository contains the backend part of the application. 
For the frontend, refer to the companion repository: https://github.com/kemalk89/TaskSync-Frontend.

# Technical Overview

- Architecture: The solution adopts principles from Clean Architecture and Domain-Driven Design (DDD)
- Target Framework: .NET 10
- EF Core 10 with PostgreSQL
- Validation through FluentValidation
- For security, JWT Bearer authentication is configured
- Login / Registration is based on ASP.NET Core Identity
- Testing is implemented using xUnit with Testcontainers for PostgreSQL

# 💻 Development

### Secret Management
Local secrets are managed with the [.NET User Secrets](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets?view=aspnetcore-8.0&tabs=windows)
feature. They are stored outside the repository and are only loaded when the app runs in the `Development` environment.

Run the commands below to init the required secrets:

```shell
# The `UserSecretsId` is already defined in `TaskSync/TaskSync.csproj`, so `dotnet user-secrets init` is not required.
# Store a secret:
dotnet user-secrets set "Auth:MachineToMachineApplication:ClientId" "<CLIENT_ID>"
dotnet user-secrets set "Auth:MachineToMachineApplication:ClientSecret" "<CLIENT_SECRET>"

# List stored secrets
dotnet user-secrets list
```


### How to run project
For local development we need a developer certificate which can be setup with ``dotnet dev-certs https --trust``.

1. Init secrets as defined above

2. Start infrastructure (database etc) ``docker compose up -d``

3. Start the application
    - Option 1 - CLI: ``dotnet run --project TaskSync``
    - Option 2 - VSCode: Hit <kbd>F5</kbd>
4. Open the application
    - Swagger-UI: https://localhost:7190/swagger/index.html
    - Database-Explorer: Use a tool like pgAdmin - username=postgres, pw=example, db=TaskSync

### Run with Docker
```shell
docker compose up -d
docker build -t tasksync -f Dockerfile_Local .
docker run -it -p 7190:7190 --name tasksync-container-local tasksync
```

# Database Development
This scripts allows to update the initial migration script. 
```sh
sh _reset_db.sh
```

# Build the project
```sh
dotnet build TaskSync.sln
```

# Testing
### Unit Tests
```sh
dotnet test -e ASPNETCORE_ENVIRONMENT=Development
```

If you are using podman and tests are not starting due to `Failed to connect to Docker endpoint at 'unix:///var/run/docker.sock'`
run this command (ensure to enable "Docker Compatibility" in podman desktop settings):
```sh
sudo ln -s ~/.local/share/containers/podman/machine/podman.sock /var/run/docker.sock
```

### Manual Testing with SwaggerUI
#### Auth0
Generate token:
```sh
curl --request POST \
--url 'https://dev-ng4mbx4gds2o61r1.eu.auth0.com/oauth/token' \
--header 'content-type: application/x-www-form-urlencoded' \
--data grant_type=client_credentials \
--data client_id=<CLIENT_ID> \
--data client_secret=<CLIENT_SECRET> \
--data audience=https://tasksync.api.de/api \
--data scope=openid
```
Copy the token and authorize in Swagger UI.

# DevOps
### Health Check Endpoint
The application exposes a basic health check endpoint used for monitoring and readiness probes:
```GET /api/health```
