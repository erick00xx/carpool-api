# SignalR: Buses Universitarios (UPT)

Guía rápida y puntual de los métodos, canales y eventos agregados para el rastreo de buses en tiempo real.

---

## 1. Métodos del Hub (Client $\to$ Server)

Los estudiantes o choferes llaman a estos métodos para escuchar las actualizaciones de los buses de su universidad:

| Método | Argumento | Cuándo se usa |
| :--- | :--- | :--- |
| `JoinUniversityBusesGroup` | `universityId: string (UUID)` | Al abrir la pantalla de buses UPT en la app para empezar a recibir ubicación en vivo. |
| `LeaveUniversityBusesGroup` | `universityId: string (UUID)` | Al salir de la pantalla de buses para dejar de consumir datos en segundo plano. |

```typescript
// Entrar al canal de buses de la UPT
await connection.invoke("JoinUniversityBusesGroup", universityId);

// Salir del canal al cerrar la vista
await connection.invoke("LeaveUniversityBusesGroup", universityId);
```

---

## 2. Eventos del Servidor (Server $\to$ Client)

### 📍 Evento: `BusLocationUpdated`
- **Cuándo se dispara**: Cada vez que el chofer en ruta envía sus coordenadas GPS (`POST /api/v1/UniversityBuses/{busId}/location`).
- **Qué hace el frontend**: Mueve el marcador/icono del bus en el mapa en tiempo real.

#### Payload JSON:
```json
{
  "busId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "busName": "Bus 01",
  "latitude": -18.005512,
  "longitude": -70.225543,
  "updatedAt": "2026-09-28T02:20:00Z"
}
```

---

### 🟢 Evento: `BusStatusUpdated`
- **Cuándo se dispara**: 
  - Cuando el chofer presiona **"Empezar a compartir ubicación"** (`PUT /{busId}/start-sharing`).
  - Cuando el chofer presiona **"Dejar de compartir"** (`PUT /{busId}/stop-sharing`).
- **Qué hace el frontend**: Cambia la etiqueta del bus entre *"En ruta ahora"* y *"Fuera de servicio"*.

#### Payload JSON:
```json
{
  "busId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "busName": "Bus 01",
  "isSharingLocation": true,
  "driverName": "Don José",
  "message": "El Bus 01 ha comenzado su recorrido y está transmitiendo ubicación en vivo.",
  "updatedAt": "2026-09-28T02:20:00Z"
}
```

---

## 3. Ejemplo Rápido de Escucha en Frontend

```typescript
// 1. Escuchar movimiento del bus en el mapa
connection.on("BusLocationUpdated", (data) => {
  // data: { busId, busName, latitude, longitude, updatedAt }
  actualizarMarcadorEnMapa(data.busId, data.latitude, data.longitude);
});

// 2. Escuchar cambio de estado (en ruta / fuera de servicio)
connection.on("BusStatusUpdated", (data) => {
  // data: { busId, busName, isSharingLocation, driverName, message }
  actualizarEstadoBusEnLista(data.busId, data.isSharingLocation);
});
```
