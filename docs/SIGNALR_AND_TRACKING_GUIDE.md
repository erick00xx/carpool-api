# Guía de SignalR, Estados Ready, Fusión y Rastreo GPS en Vivo

Esta documentación detalla los nuevos requerimientos implementados para el flujo de **Rides (paraderos con pago)**, **CampusTrips (carpool colaborativo)** y **Buses Universitarios (UPT)**.

---

## 1. Hubs de SignalR y Organización de Rutas

Para mantener una arquitectura modular y limpia, los Hubs de SignalR están estructurados de la siguiente manera:

| Módulo | Ruta del Hub | Propósito | Grupos / Canales |
| :--- | :--- | :--- | :--- |
| **Rides (Paraderos / InDriver)** | `/hubs/ride` | Rides grupales con pago | `ride:{rideId}`<br>`drivers` |
| **CampusTrips (Colaborativo)** | `/hubs/campustrip` | Carpool universitario ida y vuelta | `campustrip:{campusTripId}` |
| **Buses UPT** | `/hubs/bus` | Buses de la universidad | `university-buses:{universityId}` |

> **Nota de Compatibilidad:** El hub original `/hubs/ride` sigue admitiendo los métodos de unión a grupos de CampusTrips y Buses para no romper código antiguo del frontend. Sin embargo, se recomienda que cada sección del aplicativo se conecte a su hub dedicado.

### Autenticación en SignalR (WebSockets)
Debido a que el navegador o cliente móvil no siempre puede enviar el header `Authorization` durante el handshake de WebSockets, SignalR pasa el token por Query Parameter:
```
wss://tu-dominio/hubs/ride?access_token=<JWT_TOKEN>
wss://tu-dominio/hubs/campustrip?access_token=<JWT_TOKEN>
wss://tu-dominio/hubs/bus?access_token=<JWT_TOKEN>
```

---

## 2. Flujo de Pasajero Listo (`Ready`) y Búsqueda Automática

En los viajes tipo paradero (**Rides**), los pasajeros ahora pueden marcarse manualmente como **"Listo / Preparado"**.

### Estado en la Base de Datos
- `RidePassengerStatus.Ready` (`5`): El pasajero está físicamente listo en el paradero y esperando a sus compañeros.

### Endpoints REST
1. **Marcarse como Listo:**
   - **`POST /api/v1/RideSearch/passenger/ready`**
   - Requiere Token de usuario (`[Authorize]`).
   - El pasajero cambia su estado a `Ready`.
   - Si **TODOS** los pasajeros actuales del viaje están en estado `Ready`:
     - El viaje se cierra automáticamente (`MaxSeats = CurrentSeats`).
     - Cambia su estado a `SearchingDriver` (o `DriverAssigned` si ya tuviera chofer).
     - Notifica a los conductores disponibles (`NewRideAvailable`).
   - Si aún faltan pasajeros por marcarse:
     - Emite el evento `PassengerReadyStatusUpdated` a la sala del ride.

2. **Desmarcarse (Cancelar Listo):**
   - **`POST /api/v1/RideSearch/passenger/unready`**
   - Vuelve el estado del pasajero a `Joined`.
   - Emite el evento `PassengerReadyStatusUpdated` a la sala del ride.

### Evento SignalR emitido
- **Nombre:** `"PassengerReadyStatusUpdated"`
- **Canal:** `ride:{rideId}`
- **Payload:**
```json
{
  "rideId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "passengerUserId": "d0e12345-0000-0000-0000-000000000001",
  "passengerFirstName": "Juan",
  "status": 5, // 5 = Ready, 1 = Joined
  "readyCount": 2,
  "totalPassengers": 3,
  "allPassengersReady": false,
  "timestamp": "2026-10-13T15:30:00Z"
}
```

---

## 3. Flujo al Abandonar un Ride (`LeaveRide`)

Cuando un pasajero abandona un viaje con **`POST /api/v1/RideSearch/leave`**:

1. **Reinicio de estado para los demás compañeros:**
   - Todos los pasajeros restantes que ya habían presionado "Listo" (`Ready`) **vuelven automáticamente al estado `Joined`**.
   - Tienen la libertad de continuar la búsqueda normal de pasajeros o volver a presionar el botón "Listo" cuando lo decidan.
   - Se emite el evento SignalR: `"RidePassengersUnreadied"`.

2. **Conservación del conductor:**
   - Si el ride ya tenía un conductor asignado (`DriverId != null`), **el conductor NO es retirado**; el ride se mantiene en `DriverAssigned` con los pasajeros restantes.

3. **Reubicación / Fusión Inteligente de Rides (en segundo plano):**
   - Si el ride actual quedó sin chofer y en búsqueda (`WaitingForPassengers`), el sistema calcula los huecos disponibles (`availableSlots = MaxSeats - CurrentSeats`).
   - Si existe otro viaje compatible (mismo origen, destino y universidad) sin conductor cuyos pasajeros quepan **COMPLETOS** dentro de los huecos disponibles (`CurrentSeats <= availableSlots`):
     - **Mueve a todos los pasajeros** de ese viaje al viaje actual sin dividir grupos ni dejar a nadie solo.
     - El viaje de origen se cancela y se notifica con `"RideMerged"`.
     - El viaje receptor recibe `"PassengersMerged"`.
     - Si con la fusión el viaje receptor se llena a su capacidad máxima, pasa automáticamente a `SearchingDriver` y notifica a los choferes.

---

## 4. Rastreo GPS en Vivo del Vehículo

### ¿SignalR o Endpoint HTTP?
- **Por SignalR (Recomendado para tiempo real):**
  - El conductor puede emitir su ubicación a través del WebSocket enviando pings sin el overhead de peticiones HTTP continuas.
- **Por Endpoint HTTP (Respaldo / Fallback):**
  - Si la conexión WebSocket fluctúa o la app corre un servicio en segundo plano, el conductor puede hacer `POST` al endpoint HTTP. **El endpoint HTTP actualiza la base de datos y también retransmite el evento por SignalR a los pasajeros.**
- **Endpoint de Emergencia (Consulta Manual):**
  - Permite a los pasajeros hacer un `GET` inmediato al abrir la pantalla para pintar el vehículo en el mapa antes de que llegue el siguiente ping en vivo.

---

### A. Rides (Paraderos con Pago)

- **Enviar Ubicación vía SignalR (Cliente Conductor):**
  - Invocar en el hub `/hubs/ride`:
    ```javascript
    await connection.invoke("SendRideLocation", rideId, latitude, longitude, heading, speed);
    ```
- **Enviar Ubicación vía REST (Fallback):**
  - **`POST /api/v1/RideSearch/driver/location`**
  ```json
  {
    "latitude": -18.005421,
    "longitude": -70.251324,
    "heading": 90.5,
    "speed": 35.2
  }
  ```
- **Consultar Ubicación Manualmente (Emergencia):**
  - **`GET /api/v1/RideSearch/rides/{rideId}/location`**
- **Evento SignalR que escuchan los Pasajeros (`ride:{rideId}`):**
  - **Nombre:** `"RideLocationUpdated"`
  - **Payload:**
  ```json
  {
    "rideId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "driverId": "8aa12345-0000-0000-0000-000000000002",
    "latitude": -18.005421,
    "longitude": -70.251324,
    "heading": 90.5,
    "speed": 35.2,
    "updatedAt": "2026-10-13T15:35:10Z"
  }
  ```

---

### B. CampusTrips (Viajes Colaborativos)

- **Hub:** `/hubs/campustrip`
- **Enviar Ubicación vía SignalR:**
  ```javascript
  await connection.invoke("SendCampusTripLocation", campusTripId, latitude, longitude, heading, speed);
  ```
- **Enviar Ubicación vía REST:**
  - **`POST /api/v1/CampusTrips/{campusTripId}/location`**
- **Consultar Ubicación Manualmente:**
  - **`GET /api/v1/CampusTrips/{campusTripId}/location`**
- **Evento SignalR que escuchan los Pasajeros (`campustrip:{campusTripId}`):**
  - **Nombre:** `"CampusTripLocationUpdated"`
  - **Payload:**
  ```json
  {
    "campusTripId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "driverUserId": "7bb12345-0000-0000-0000-000000000003",
    "latitude": -18.006112,
    "longitude": -70.252001,
    "heading": 180.0,
    "speed": 28.0,
    "updatedAt": "2026-10-13T15:36:00Z"
  }
  ```

---

### C. Buses Universitarios (UPT)

- **Hub:** `/hubs/bus`
- **Canal de Suscripción:** `university-buses:{universityId}`
  - El estudiante llama a `await connection.invoke("JoinUniversityBusesGroup", universityId)` al entrar a la sección de buses.
  - Al salir de la sección, llama a `await connection.invoke("LeaveUniversityBusesGroup", universityId)`.
- **Enviar Ubicación vía SignalR:**
  ```javascript
  await connection.invoke("SendBusLocation", busId, busName, universityId, latitude, longitude);
  ```
- **Enviar Ubicación vía REST:**
  - **`POST /api/v1/UniversityBuses/{busId}/location`**
- **Consultar Ubicación Manualmente:**
  - **`GET /api/v1/UniversityBuses/{busId}/location`**
- **Evento SignalR recibido por los Estudiantes:**
  - **Nombre:** `"BusLocationUpdated"`
  - **Payload:**
  ```json
  {
    "busId": "11a12345-0000-0000-0000-000000000004",
    "busName": "Bus 01",
    "latitude": -18.004100,
    "longitude": -70.249800,
    "updatedAt": "2026-10-13T15:37:00Z"
  }
  ```
