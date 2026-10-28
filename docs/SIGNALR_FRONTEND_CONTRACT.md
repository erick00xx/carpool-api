# CONTRATO SIGNALR - ESPECIFICACIÓN TÉCNICA FRONTEND / IA

## 1. Conexión y Autenticación
Todas las conexiones requieren token JWT en query string:
- Formato: `wss://<HOST_API><HUB_PATH>?access_token=<JWT_TOKEN>`
- Transversal a todos los hubs.

---

## 2. Hub: Rides (Paraderos / InDriver)

- **Ruta del Hub:** `/hubs/ride`
- **Grupos:**
  - `ride:{rideId}` → Grupo del viaje (pasajeros + conductor asignado).
  - `drivers` → Grupo global de conductores buscando viajes disponibles.

### 2.1. Métodos Invocables por el Cliente (`connection.invoke`)

| Método | Argumentos | Descripción |
| :--- | :--- | :--- |
| `JoinRideGroup` | `rideId: string (UUID)` | Unirse a la sala del viaje tras crear o unirse a un ride. |
| `LeaveRideGroup` | `rideId: string (UUID)` | Salir de la sala del viaje (al cancelar/abandonar). |
| `JoinDriversGroup` | *Ninguno* | El conductor se conecta para recibir viajes disponibles. |
| `LeaveDriversGroup` | *Ninguno* | El conductor sale de la lista disponible (cuando toma un viaje). |
| `SendRideLocation` | `rideId: string (UUID)`, `latitude: number`, `longitude: number`, `heading?: number`, `speed?: number` | El conductor transmite su ubicación GPS en vivo por WebSocket a los pasajeros. |

### 2.2. Eventos Emitidos por el Servidor (`connection.on`)

#### 🟡 `PassengerReadyStatusUpdated`
Emitido al grupo `ride:{rideId}` cuando un pasajero cambia a "Listo" (`Ready`) o cancela ("No Listo").
```typescript
interface PassengerReadyStatusEvent {
  rideId: string; // UUID
  passengerUserId: string; // UUID
  passengerFirstName: string;
  status: 1 | 5; // 1 = Joined, 5 = Ready
  readyCount: number; // Cantidad de listos actualmente
  totalPassengers: number; // Total de pasajeros en el grupo
  allPassengersReady: boolean; // true si todos están listos
  timestamp: string; // ISO 8601
}
```

#### 🔄 `RidePassengersUnreadied`
Emitido al grupo `ride:{rideId}` cuando un pasajero abandona el ride y los demás que estaban en `Ready` vuelven a `Joined`.
```typescript
interface RidePassengersUnreadiedEvent {
  rideId: string; // UUID
  reason: string;
  unreadiedPassengerUserIds: string[]; // UUIDs reseteados a Joined
  timestamp: string; // ISO 8601
}
```

#### 🔀 `RideMerged`
Emitido al grupo del ride que fue absorbido/fusionado automáticamente con otro compatible.
```typescript
interface RideMergedEvent {
  sourceRideId: string; // UUID del ride que se cancela
  targetRideId: string; // UUID del nuevo ride al que se deben unir
  message: string;
  newCurrentSeats: number;
  maxSeats: number;
  mergedAt: string; // ISO 8601
}
```

#### 👥 `PassengersMerged`
Emitido al grupo receptor indicando que llegaron nuevos pasajeros de otro ride.
```typescript
interface PassengersMergedEvent {
  rideId: string; // UUID
  newCurrentSeats: number;
  maxSeats: number;
  message: string;
}
```

#### 📍 `RideLocationUpdated`
Emitido al grupo `ride:{rideId}` con la ubicación GPS en vivo del vehículo del conductor.
```typescript
interface RideLocationUpdatedEvent {
  rideId: string; // UUID
  driverId: string | null; // UUID
  latitude: number;
  longitude: number;
  heading?: number | null;
  speed?: number | null;
  updatedAt: string; // ISO 8601
}
```

#### 🟢 `PassengerJoined`
Emitido al grupo `ride:{rideId}` cuando un nuevo pasajero entra al viaje.
```typescript
interface PassengerJoinedEvent {
  rideId: string; // UUID
  passengerFirstName: string;
  currentSeats: number;
  maxSeats: number;
  allPassengerNames: string[];
  totalPrice: number;
  pricePerPassenger: number;
}
```

#### 🏁 `RideReady`
Emitido al grupo `ride:{rideId}` cuando el viaje se llena o todos están `Ready`, y pasa a buscar conductor (`SearchingDriver`).
```typescript
interface RideReadyEvent {
  rideId: string; // UUID
  passengerCount: number;
  stopPointName: string;
  totalPrice: number;
  pricePerPassenger: number;
}
```

#### 🚗 `NewRideAvailable`
Emitido al grupo global `"drivers"` cuando un ride entra en estado `SearchingDriver`.
```typescript
interface NewRideAvailableEvent {
  rideId: string; // UUID
  originStopPointId: string; // UUID
  originStopPointName: string;
  passengerCount: number;
  createdAt: string; // ISO 8601
  totalPrice: number;
}
```

#### 🚘 `DriverAssigned`
Emitido al grupo `ride:{rideId}` cuando un chofer toma el viaje.
```typescript
interface DriverAssignedEvent {
  rideId: string; // UUID
  driverFirstName: string;
  driverLastName: string;
  vehicleBrand?: string;
  vehicleModel?: string;
  vehiclePlate?: string;
  vehicleColor?: string;
  totalPrice: number;
  pricePerPassenger: number;
}
```

#### 🚪 `PassengerLeft`
Emitido al grupo `ride:{rideId}` cuando un pasajero abandona el viaje.
```typescript
interface PassengerLeftEvent {
  rideId: string; // UUID
  passengerUserId: string; // UUID
  passengerFirstName: string;
  currentSeats: number;
  maxSeats: number;
  allPassengerNames: string[];
  totalPrice: number;
  pricePerPassenger: number;
}
```

#### 🚫 `RideCancelled`
Emitido al grupo `ride:{rideId}` cuando el viaje se cancela (ej: se quedaron sin pasajeros).
```typescript
interface RideCancelledEvent {
  rideId: string; // UUID
  reason: string;
  cancelledAt: string; // ISO 8601
}
```

#### ⚠️ `RideNoLongerAvailable`
Emitido al grupo global `"drivers"` si un ride que estaba en búsqueda vuelve a fase de espera o se cancela.
```typescript
interface RideNoLongerAvailableEvent {
  rideId: string; // UUID
  reason: string;
}
```

#### 📍 `DriverArrived`
Emitido al grupo `ride:{rideId}` cuando el conductor notifica que llegó al paradero de origen.
```typescript
interface DriverArrivedEvent {
  rideId: string; // UUID
  message: string;
  arrivedAt: string; // ISO 8601
}
```

#### 🎟️ `PassengerConfirmedBoarding`
Emitido al grupo `ride:{rideId}` cuando un pasajero confirma su abordaje.
```typescript
interface PassengerConfirmedBoardingEvent {
  rideId: string; // UUID
  passengerUserId: string; // UUID
  passengerFirstName: string;
  message: string;
  confirmedPassengerUserIds: string[]; // UUIDs que ya abordaron
}
```

#### 🚀 `RideStarted`
Emitido al grupo `ride:{rideId}` cuando el viaje inicia su trayecto.
```typescript
interface RideStartedEvent {
  rideId: string; // UUID
  message: string;
  startedAt: string; // ISO 8601
  totalPrice: number;
  pricePerPassenger: number;
}
```

#### ✅ `RideCompleted`
Emitido al grupo `ride:{rideId}` cuando el conductor completa el viaje.
```typescript
interface RideCompletedEvent {
  rideId: string; // UUID
  message: string;
  completedAt: string; // ISO 8601
  totalPrice: number;
  pricePerPassenger: number;
}
```

---

## 3. Hub: CampusTrips (Carpool Colaborativo UPT)

- **Ruta del Hub:** `/hubs/campustrip`
- **Grupos:**
  - `campustrip:{campusTripId}` → Ocupantes del viaje universitario colaborativo.

### 3.1. Métodos Invocables por el Cliente (`connection.invoke`)

| Método | Argumentos | Descripción |
| :--- | :--- | :--- |
| `JoinCampusTripGroup` | `tripId: string (UUID)` | Unirse al canal del viaje universitario (conductor y pasajeros). |
| `LeaveCampusTripGroup` | `tripId: string (UUID)` | Salir del canal al cancelar o finalizar. |
| `SendCampusTripLocation` | `tripId: string (UUID)`, `latitude: number`, `longitude: number`, `heading?: number`, `speed?: number` | El conductor transmite coordenadas GPS en vivo del auto a los pasajeros. |

### 3.2. Eventos Emitidos por el Servidor (`connection.on`)

#### 📍 `CampusTripLocationUpdated`
Emitido al grupo `campustrip:{campusTripId}` con la ubicación GPS del auto del compañero conductor.
```typescript
interface CampusTripLocationUpdatedEvent {
  campusTripId: string; // UUID
  driverUserId: string | null; // UUID
  latitude: number;
  longitude: number;
  heading?: number | null;
  speed?: number | null;
  updatedAt: string; // ISO 8601
}
```

#### 🙋 `CampusJoinRequested`
Emitido al conductor cuando un alumno solicita unirse a su ruta de salida.
```typescript
interface CampusJoinRequestedEvent {
  campusTripId: string; // UUID
  campusTripPassengerId: string; // UUID
  passengerUserId: string; // UUID
  passengerName: string;
  dropoffReference: string;
  requestedAt: string; // ISO 8601
}
```

#### 👍 `CampusPassengerAccepted`
Emitido al pasajero cuando el conductor acepta llevarlo.
```typescript
interface CampusPassengerAcceptedEvent {
  campusTripId: string; // UUID
  campusTripPassengerId: string; // UUID
  driverName: string;
  driverPhoneNumber?: string | null;
  vehicleInfo: string;
  vehiclePlate: string;
  vehicleColor: string;
  originLatitude?: number | null;
  originLongitude?: number | null;
  originReference?: string | null;
  availableSeatsRemaining: number;
  message: string;
}
```

#### 👎 `CampusPassengerRejected`
Emitido al pasajero cuando el conductor no acepta su solicitud.
```typescript
interface CampusPassengerRejectedEvent {
  campusTripId: string; // UUID
  reason?: string | null;
  message: string;
}
```

#### 🚗 `CampusTripStarted`
Emitido al grupo `campustrip:{campusTripId}` cuando el auto inicia el recorrido.
```typescript
interface CampusTripStartedEvent {
  campusTripId: string; // UUID
  startedAt: string; // ISO 8601
  message: string;
}
```

#### 🏁 `CampusTripCompleted`
Emitido al grupo `campustrip:{campusTripId}` cuando llegan al destino.
```typescript
interface CampusTripCompletedEvent {
  campusTripId: string; // UUID
  completedAt: string; // ISO 8601
  message: string;
}
```

#### ❌ `CampusTripCancelledByDriver`
Emitido a los pasajeros cuando el conductor cancela el viaje.
```typescript
interface CampusTripCancelledByDriverEvent {
  campusTripId: string; // UUID
  driverName: string;
  reason?: string | null;
  message: string;
  cancelledAt: string; // ISO 8601
}
```

#### 🚶 `CampusPassengerCancelled`
Emitido al conductor cuando un pasajero cancela su solicitud o recojo.
```typescript
interface CampusPassengerCancelledEvent {
  campusTripId: string; // UUID
  campusTripPassengerId: string; // UUID
  passengerName: string;
  reason?: string | null;
  availableSeatsNow: number;
  message: string;
  cancelledAt: string; // ISO 8601
}
```

---

## 4. Hub: Buses Universitarios (UPT) - Soporte Multi-Ruta

- **Ruta del Hub:** `/hubs/bus` (o `/hubs/ride`)
- **Grupos:**
  - `university-buses:{universityId}` → Todos los alumnos y choferes suscritos a la flota general de buses de la universidad.
  - `university-buses:{universityId}:{routeName}` → Canal específico para una ruta concreta (ej: `university-buses:guid:ruta a`, `university-buses:guid:ruta b`).

### 4.1. Métodos Invocables por el Cliente (`connection.invoke`)

| Método | Argumentos | Descripción |
| :--- | :--- | :--- |
| `JoinUniversityBusesGroup` | `universityId: string (UUID)`, `routeName?: string (opcional)` | Estudiante entra a la vista de buses. Si envía `routeName` (ej: `"Ruta A"`), se suscribe al canal general y al de esa ruta. |
| `LeaveUniversityBusesGroup` | `universityId: string (UUID)`, `routeName?: string (opcional)` | Estudiante sale de la vista de buses. |
| `SendBusLocation` | `busId: UUID`, `busName: string`, `universityId: UUID`, `latitude: number`, `longitude: number`, `routeName?: string`, `routeDestination?: string`, `heading?: number`, `speed?: number` | Chofer del bus transmite ping de GPS directamente por WebSocket a 1 Hz. |

### 4.2. Eventos Emitidos por el Servidor (`connection.on`)

#### 📍 `BusLocationUpdated`
Emitido al grupo `university-buses:{universityId}` y al grupo de la ruta `university-buses:{universityId}:{routeName}` cuando el bus transmite sus coordenadas.
```typescript
interface BusLocationUpdatedEvent {
  busId: string; // UUID
  busName: string; // Ej: "Bus 01"
  routeName?: string | null; // Ej: "Ruta A", "Ruta B"
  routeDestination?: string | null; // Ej: "Cono Sur"
  latitude: number;
  longitude: number;
  heading?: number | null; // Orientación en grados (0 - 360)
  speed?: number | null; // Velocidad en km/h o m/s
  updatedAt: string; // ISO 8601
}
```

#### 🚌 `BusStatusUpdated`
Emitido a los grupos cuando un bus empieza a trabajar o finaliza su jornada.
```typescript
interface BusStatusUpdatedEvent {
  busId: string; // UUID
  busName: string; // Ej: "Bus 01"
  routeName?: string | null; // Ej: "Ruta A", "Ruta B"
  routeDestination?: string | null; // Ej: "Cono Sur"
  isSharingLocation: boolean; // true = en ruta / trabajando, false = jornada finalizada
  driverName?: string | null;
  message: string;
  updatedAt: string; // ISO 8601
}
```

---

## 5. Manejo de Ciclo de Vida y Reconexión (Ejemplo en TypeScript / JS)

```typescript
import * as signalR from "@microsoft/signalr";

const token = "TU_TOKEN_JWT";
const connection = new signalR.HubConnectionBuilder()
  .withUrl("https://tu-api.com/hubs/ride?access_token=" + token, {
    skipNegotiation: false,
    transport: signalR.HttpTransportType.WebSockets
  })
  .withAutomaticReconnect([0, 2000, 5000, 10000]) // Reintentos inmediatos, 2s, 5s, 10s
  .configureLogging(signalR.LogLevel.Information)
  .build();

// Al reconectar exitosamente, volver a unirse al grupo activo
connection.onreconnected(async (connectionId) => {
  console.log("Reconectado:", connectionId);
  if (activeRideId) {
    await connection.invoke("JoinRideGroup", activeRideId);
  }
});

// Iniciar conexión
await connection.start();
```
