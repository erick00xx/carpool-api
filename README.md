# CarpoolApi

API ASP.NET Core para carpool/colectivos con PostgreSQL, JWT, EF Core y Docker.

## Stack

- .NET 10 / ASP.NET Core Web API
- Entity Framework Core
- PostgreSQL 16
- JWT Authentication
- SignalR
- Swagger / OpenAPI
- Docker / Docker Compose

## Qué resuelve el MVP

El MVP maneja dos flujos principales:

1. Usuario fuera de la universidad:
   - se acerca a un `StopPoint` externo,
   - valida perímetro,
   - busca un ride hacia la universidad,
   - si no existe, crea uno,
   - si existe, se une al ride disponible.

2. Usuario dentro de la universidad:
   - se acerca a un `StopPoint` interno del campus,
   - pide un destino hacia otro `StopPoint` permitido,
   - se crea o encuentra un ride que coincida con ese origen y destino.

## Flujo MVP

```mermaid
flowchart TD
    A[Usuario abre la app] --> B[Envía su ubicación]
    B --> C{Está dentro del radio de un StopPoint?}
    C -- No --> D[No se permite buscar ride]
    C -- Sí --> E{Tipo de flujo}

    E -- Desde afuera --> F[Origen = StopPoint externo]
    F --> G[Destino implícito: Universidad]
    G --> H[Buscar ride activo hacia la universidad]
    H --> I{Existe ride con cupo?}
    I -- Sí --> J[Unirse como RidePassenger]
    I -- No --> K[Crear Ride + Unirse como RidePassenger creador]

    E -- Desde universidad --> L[Origen = StopPoint interno]
    L --> M[Usuario elige destino dentro del campus/salida]
    M --> N[Buscar ride activo con mismo origen y destino]
    N --> O{Existe ride con cupo?}
    O -- Sí --> P[Unirse como RidePassenger]
    O -- No --> Q[Crear Ride + Unirse como RidePassenger creador]

    J --> R[Se notifican cambios mediante websockets]
    K --> R
    P --> R
    Q --> R
    R --> S[Ride se completa o se cancela]
```

## Estructura principal

- `Models/` contiene las entidades del dominio.
- `Controllers/` expone los endpoints HTTP.
- `Services/` contiene la lógica de negocio.
- `Data/` contiene el `DbContext` de EF Core.
- `Shared/` contiene tipos comunes como `Result` y `PagedResult`.

## Variables de entorno

El proyecto usa un archivo `.env` local.

Ejemplo de variables requeridas:

```env
POSTGRES_USER=postgres
POSTGRES_PASSWORD=your_password
POSTGRES_DB=CarpoolDB
POSTGRES_HOST_PORT=5123
POSTGRES_INTERNAL_PORT=5432

APP_HOST_PORT=6666
APP_INTERNAL_PORT=66

ASPNETCORE_ENVIRONMENT=Development

ConnectionStrings__DefaultConnection=Host=db;Port=5432;Username=postgres;Password=your_password;Database=CarpoolDB
Jwt__Key=your_jwt_key
Jwt__Issuer=CarpoolApi
Jwt__Audience=CarpoolApiUsers
Jwt__ExpireDays=7
```

## Ejecutar con Docker

1. Crear el volumen de PostgreSQL:

```bash
docker volume create carpool-db-data
```

2. Levantar los contenedores:

```bash
docker compose up --build -d
```

3. Ver logs de la API:

```bash
docker compose logs -f app
```
