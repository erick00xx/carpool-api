# SignalR: Buses Universitarios (UPT) - Soporte Multi-Ruta

Guía rápida y puntual de los métodos, canales y eventos para el rastreo de buses de la universidad en tiempo real, con soporte para rutas simultáneas (ej: Ruta A y Ruta B con distintos destinos y bajadas).

---

## 1. Canales / Grupos de SignalR

| Canal / Grupo | Formato | Quiénes se unen |
| :--- | :--- | :--- |
| **Canal General del Campus** | `university-buses:{universityId}` | Estudiantes que quieren ver todos los buses activos de la universidad. |
| **Canal por Ruta Específica** | `university-buses:{universityId}:{routeName}` | Estudiantes que solo desean seguir una ruta (ej: `university-buses:guid:ruta a`). |

---

## 2. Métodos del Hub (Client $\to$ Server)

Ruta del Hub: `/hubs/bus` (o `/hubs/ride`)

| Método | Argumentos | Cuándo se usa |
| :--- | :--- | :--- |
| `JoinUniversityBusesGroup` | `universityId: string (UUID)`, `routeName?: string (opcional)` | Al abrir la pantalla de buses UPT en la app. Si se especifica `routeName` (ej: `"Ruta A"`), se suscribe tanto al canal general como al de la ruta. |
| `LeaveUniversityBusesGroup` | `universityId: string (UUID)`, `routeName?: string (opcional)` | Al salir de la pantalla de buses para dejar de consumir datos en segundo plano. |
| `SendBusLocation` | `busId: UUID`, `busName: string`, `universityId: UUID`, `latitude: number`, `longitude: number`, `routeName?: string`, `routeDestination?: string`, `heading?: number`, `speed?: number` | Chofer transmite ubicación GPS directa por WebSocket a 1 Hz sin sobrecarga HTTP. |

```typescript
// Suscribirse a todos los buses de la universidad
await connection.invoke("JoinUniversityBusesGroup", universityId);

// O suscribirse únicamente a la "Ruta A"
await connection.invoke("JoinUniversityBusesGroup", universityId, "Ruta A");

// Salir del canal
await connection.invoke("LeaveUniversityBusesGroup", universityId, "Ruta A");
```

---

## 3. Eventos del Servidor (Server $\to$ Client)

### 📍 Evento: `BusLocationUpdated`
- **Cuándo se dispara**: Cada vez que el chofer en ruta envía sus coordenadas GPS (por endpoint HTTP o WebSocket `SendBusLocation`).
- **Qué hace el frontend**: Mueve el marcador/icono del bus en el mapa en tiempo real, mostrando su ruta asignada.

#### Payload JSON:
```json
{
  "busId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "busName": "Bus 01",
  "routeName": "Ruta A",
  "routeDestination": "Cono Sur",
  "latitude": -18.005512,
  "longitude": -70.225543,
  "heading": 142.5,
  "speed": 34.2,
  "updatedAt": "2026-10-28T10:20:00Z"
}
```

---

### 🟢 Evento: `BusStatusUpdated`
- **Cuándo se dispara**: 
  - Cuando el chofer presiona **"Empezar a compartir ubicación"** (`PUT /api/v1/UniversityBuses/{busId}/start-sharing`).
  - Cuando el chofer presiona **"Dejar de compartir"** (`PUT /api/v1/UniversityBuses/{busId}/stop-sharing`).
- **Qué hace el frontend**: Cambia la tarjeta del bus entre *"En ruta ahora (Ruta A)"* y *"Fuera de servicio"*.

#### Payload JSON:
```json
{
  "busId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "busName": "Bus 01",
  "routeName": "Ruta A",
  "routeDestination": "Cono Sur",
  "isSharingLocation": true,
  "driverName": "Don José",
  "message": "El Bus 01 (Ruta A) ha comenzado su recorrido y está transmitiendo ubicación en vivo.",
  "updatedAt": "2026-10-28T10:20:00Z"
}
```

---

## 4. Ejemplo Rápido de Escucha en Frontend

```typescript
// 1. Escuchar movimiento de cualquier bus o bus de la ruta
connection.on("BusLocationUpdated", (data) => {
  // data: { busId, busName, routeName, routeDestination, latitude, longitude, heading, speed, updatedAt }
  console.log(`Bus ${data.busName} (${data.routeName} -> ${data.routeDestination}) en [${data.latitude}, ${data.longitude}]`);
  actualizarMarcadorEnMapa(data.busId, data.latitude, data.longitude, data.heading);
});

// 2. Escuchar cambio de estado (en ruta / fuera de servicio)
connection.on("BusStatusUpdated", (data) => {
  // data: { busId, busName, routeName, routeDestination, isSharingLocation, driverName, message }
  actualizarEstadoBusEnLista(data.busId, data.isSharingLocation, data.routeName);
});
```
