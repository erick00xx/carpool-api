# Documentación de SignalR: Módulo CampusTrips (Movilidad Universitaria Colaborativa)

Esta guía técnica está diseñada para que el equipo **Frontend** (o su agente de IA) integre en tiempo real todos los eventos, canales, suscripciones a grupos y payloads del módulo `CampusTrips`.

---

## 1. Conexión y Autenticación al Hub

### URL del Hub
```
WS / WSS:  https://<TU_DOMINIO_O_IP>/hubs/ride
Local:     http://localhost:6666/hubs/ride
```

### Autenticación JWT por Query String
Debido a que WebSockets en navegadores y apps móviles no puede enviar el header estándar `Authorization: Bearer <token>`, el token se envía en el query parameter `access_token`. El backend ya está configurado para extraerlo de allí.

#### Ejemplo de Conexión en TypeScript / JavaScript (@microsoft/signalr):
```typescript
import * as signalR from "@microsoft/signalr";

const token = "TU_JWT_TOKEN_AQUI";

const connection = new signalR.HubConnectionBuilder()
  .withUrl("http://localhost:6666/hubs/ride", {
    accessTokenFactory: () => token,
    skipNegotiation: false,
    transport: signalR.HttpTransportType.WebSockets | signalR.HttpTransportType.LongPolling
  })
  .withAutomaticReconnect([0, 2000, 5000, 10000])
  .configureLogging(signalR.LogLevel.Information)
  .build();

await connection.start();
console.log("Conectado exitosamente a RideHub!");
```

---

## 2. Métodos que el Cliente Invoca en el Hub (Client -> Server)

El cliente puede unirse a grupos de viaje colaborativo para recibir eventos masivos del vehículo.

| Método Hub | Argumentos | Descripción |
| :--- | :--- | :--- |
| `JoinCampusTripGroup` | `campusTripId: string (UUID)` | Une la conexión del usuario al grupo del viaje `campustrip:{campusTripId}`. Debe llamarse cuando el conductor inicia o el pasajero es aceptado. |
| `LeaveCampusTripGroup` | `campusTripId: string (UUID)` | Retira al usuario del grupo del viaje (al cancelar o completarse el viaje). |

#### Ejemplo de invocación:
```typescript
// Al ser aceptado en un viaje o al crear una oferta de conductor
await connection.invoke("JoinCampusTripGroup", campusTripId);

// Al cancelar o salir del viaje
await connection.invoke("LeaveCampusTripGroup", campusTripId);
```

---

## 3. Catálogo de Eventos en Tiempo Real (Server -> Client)

El backend emite eventos a través de dos mecanismos:
1. **Directo al Usuario (`Clients.User(userId)`)**: Notificación privada usando el `NameIdentifier` del JWT. El cliente no necesita unirse a ningún grupo especial para recibir estos eventos; solo necesita tener la conexión activa con su token.
2. **Al Grupo del Viaje (`Clients.Group("campustrip:{campusTripId}")`)**: Para eventos que afectan a todos los ocupantes del vehículo al mismo tiempo.

---

### Evento 1: `CampusJoinRequested`
- **Destinatario**: Conductor (`DriverUserId`).
- **Cuándo se dispara**: Un estudiante en el campus solicita unirse al auto en el regreso (`FromUniversity`).
- **Uso Frontend**: Mostrar modal o alerta al conductor con la referencia de bajada del alumno y botones "Aceptar" / "Rechazar".

#### Payload JSON:
```json
{
  "campusTripId": "a1b2c3d4-0000-0000-0000-000000000001",
  "campusTripPassengerId": "b2c3d4e5-0000-0000-0000-000000000002",
  "passengerUserId": "c3d4e5f6-0000-0000-0000-000000000003",
  "passengerName": "Andrea Flores",
  "dropoffReference": "Bajo en el Óvalo Bolognesi frente al banco",
  "requestedAt": "2026-09-22T14:30:00Z"
}
```

---

### Evento 2: `CampusPassengerAccepted`
- **Destinatario**: Pasajero (`PassengerUserId`).
- **Cuándo se dispara**: El conductor acepta recoger al pasajero (tanto en `ToUniversity` como en `FromUniversity`).
- **Uso Frontend**: Cambiar la pantalla del pasajero de "Buscando conductor" a "Conductor en camino / Asignado", mostrando los datos del auto y dónde está ubicado en el campus.

#### Payload JSON:
```json
{
  "campusTripId": "a1b2c3d4-0000-0000-0000-000000000001",
  "campusTripPassengerId": "b2c3d4e5-0000-0000-0000-000000000002",
  "driverName": "Carlos Pérez",
  "driverPhoneNumber": "952123456",
  "vehicleInfo": "Toyota Yaris",
  "vehiclePlate": "Z1A-234",
  "vehicleColor": "Negro Metálico",
  "originLatitude": -18.0055,
  "originLongitude": -70.2255,
  "originReference": "Estacionamiento Puerta 2, frente a Ingeniería",
  "availableSeatsRemaining": 2,
  "message": "Tu compañero ha aceptado llevarte en su auto."
}
```

---

### Evento 3: `CampusPassengerRejected`
- **Destinatario**: Pasajero (`PassengerUserId`).
- **Cuándo se dispara**: El conductor rechaza la solicitud de regreso porque la bajada no le queda al paso.
- **Uso Frontend**: Notificar al alumno que su solicitud fue rechazada para que pueda postular a otro auto disponible.

#### Payload JSON:
```json
{
  "campusTripId": "a1b2c3d4-0000-0000-0000-000000000001",
  "reason": "Ruta no compatible, voy por otra avenida",
  "message": "El conductor no podrá llevarte en esta ocasión (ruta no compatible)."
}
```

---

### Evento 4: `CampusPassengerCancelled`
- **Destinatario**: Conductor (`DriverUserId`).
- **Cuándo se dispara**: Un pasajero cancela su recojo (ej. pasó su micro o ya no viajará).
- **Uso Frontend**: Mostrar notificación al conductor de que el pasajero se bajó del viaje y actualizar el contador de asientos disponibles en la UI.

#### Payload JSON:
```json
{
  "campusTripId": "a1b2c3d4-0000-0000-0000-000000000001",
  "campusTripPassengerId": "b2c3d4e5-0000-0000-0000-000000000002",
  "passengerName": "Juan Gómez",
  "reason": "Pasó mi micro antes de que llegara el auto",
  "availableSeatsNow": 3,
  "message": "Un pasajero ha cancelado su recojo. El asiento ha sido liberado.",
  "cancelledAt": "2026-09-22T14:45:00Z"
}
```

---

### Evento 5: `CampusTripCancelledByDriver`
- **Destinatario**: Todos los pasajeros aceptados o en espera de ese viaje.
- **Cuándo se dispara**: 
  - El conductor cancela el viaje completo, O
  - El conductor retira a un pasajero específico (ej: no se presentó en el punto).
- **Uso Frontend**: Redirigir al pasajero a la vista principal y mostrar alerta: *"El viaje fue cancelado por el conductor"*.

#### Payload JSON:
```json
{
  "campusTripId": "a1b2c3d4-0000-0000-0000-000000000001",
  "driverName": "Carlos Pérez",
  "reason": "Tuve una emergencia familiar / Pasajero no se presentó",
  "message": "El conductor ha cancelado el viaje.",
  "cancelledAt": "2026-09-22T15:00:00Z"
}
```

---

### Evento 6: `CampusTripStarted`
- **Destinatario**: Grupo `campustrip:{campusTripId}` y a cada pasajero individual.
- **Cuándo se dispara**: El conductor presiona `POST /api/v1/CampusTrips/{campusTripId}/start`.
- **Uso Frontend**: Pasar el estado de la UI a "Viaje en curso" (`InProgress`) y mostrar vista de mapa en movimiento.

#### Payload JSON:
```json
{
  "campusTripId": "a1b2c3d4-0000-0000-0000-000000000001",
  "startedAt": "2026-09-22T15:10:00Z",
  "message": "El auto ha iniciado el viaje."
}
```

---

### Evento 7: `CampusTripCompleted`
- **Destinatario**: Grupo `campustrip:{campusTripId}` y a cada pasajero individual.
- **Cuándo se dispara**: El conductor presiona `POST /api/v1/CampusTrips/{campusTripId}/complete`.
- **Uso Frontend**: Mostrar pantalla de "Viaje finalizado con éxito" y sugerir calificar la experiencia solidaria.

#### Payload JSON:
```json
{
  "campusTripId": "a1b2c3d4-0000-0000-0000-000000000001",
  "completedAt": "2026-09-22T15:35:00Z",
  "message": "Han llegado al destino con éxito."
}
```

---

## 4. Diagrama de Flujo de Eventos

### Flujo A: De Ida (Calle -> Universidad)
```mermaid
sequenceDiagram
    autonumber
    actor Pasajero as Pasajero en Calle
    participant Hub as SignalR (RideHub)
    actor Conductor as Conductor en Auto

    Note over Pasajero: POST /to-university/request
    Note over Conductor: GET /to-university/nearby-passengers
    Note over Conductor: POST /to-university/accept-passenger/{campusTripPassengerId}
    
    Hub-->>Pasajero: Evento: "CampusPassengerAccepted"<br/>(Datos del auto, placa y asientos)
    
    Conductor->>Hub: invoke("JoinCampusTripGroup", campusTripId)
    Pasajero->>Hub: invoke("JoinCampusTripGroup", campusTripId)

    Note over Conductor: POST /{campusTripId}/start
    Hub-->>Pasajero: Evento: "CampusTripStarted"
    
    Note over Conductor: POST /{campusTripId}/complete
    Hub-->>Pasajero: Evento: "CampusTripCompleted"
```

### Flujo B: De Regreso (Universidad -> Casa/Zona)
```mermaid
sequenceDiagram
    autonumber
    actor Pasajero as Pasajero en UPT
    participant Hub as SignalR (RideHub)
    actor Conductor as Conductor en UPT

    Note over Conductor: POST /from-university/offer (Con OriginReference en campus)
    Note over Pasajero: GET /from-university/available-trips
    Note over Pasajero: POST /from-university/{campusTripId}/join-request (Con DropoffReference)

    Hub-->>Conductor: Evento: "CampusJoinRequested"<br/>(Nombre del alumno y dónde baja)

    alt Conductor Acepta
        Note over Conductor: PUT /{campusTripId}/join-requests/{campusTripPassengerId}/respond (accept=true)
        Hub-->>Pasajero: Evento: "CampusPassengerAccepted"<br/>(Ubicación del auto en campus)
    else Conductor Rechaza
        Note over Conductor: PUT /{campusTripId}/join-requests/{campusTripPassengerId}/respond (accept=false)
        Hub-->>Pasajero: Evento: "CampusPassengerRejected"<br/>(Motivo de ruta no compatible)
    end
```

### Flujo C: Cancelación por Pasajero
```mermaid
sequenceDiagram
    autonumber
    actor Pasajero as Pasajero
    participant Hub as SignalR (RideHub)
    actor Conductor as Conductor

    Note over Pasajero: POST /passenger/cancel
    Hub-->>Conductor: Evento: "CampusPassengerCancelled"<br/>(Asiento liberado disponible +1)
```

---

## 5. Plantilla de Código para el Frontend (Service / Hook de SignalR)

```typescript
// CampusTripSignalRService.ts
import * as signalR from "@microsoft/signalr";

export class CampusTripSignalRService {
  private hubConnection: signalR.HubConnection;

  constructor(hubUrl: string, getToken: () => string) {
    this.hubConnection = new signalR.HubConnectionBuilder()
      .withUrl(hubUrl, {
        accessTokenFactory: getToken,
        transport: signalR.HttpTransportType.WebSockets | signalR.HttpTransportType.LongPolling
      })
      .withAutomaticReconnect()
      .build();
  }

  public async start(): Promise<void> {
    if (this.hubConnection.state === signalR.HubConnectionState.Disconnected) {
      await this.hubConnection.start();
    }
  }

  public async stop(): Promise<void> {
    await this.hubConnection.stop();
  }

  // Grupos
  public async joinTripGroup(campusTripId: string): Promise<void> {
    await this.hubConnection.invoke("JoinCampusTripGroup", campusTripId);
  }

  public async leaveTripGroup(campusTripId: string): Promise<void> {
    await this.hubConnection.invoke("LeaveCampusTripGroup", campusTripId);
  }

  // Suscriptores de Eventos
  public onJoinRequested(callback: (data: any) => void): void {
    this.hubConnection.on("CampusJoinRequested", callback);
  }

  public onPassengerAccepted(callback: (data: any) => void): void {
    this.hubConnection.on("CampusPassengerAccepted", callback);
  }

  public onPassengerRejected(callback: (data: any) => void): void {
    this.hubConnection.on("CampusPassengerRejected", callback);
  }

  public onPassengerCancelled(callback: (data: any) => void): void {
    this.hubConnection.on("CampusPassengerCancelled", callback);
  }

  public onTripCancelledByDriver(callback: (data: any) => void): void {
    this.hubConnection.on("CampusTripCancelledByDriver", callback);
  }

  public onTripStarted(callback: (data: any) => void): void {
    this.hubConnection.on("CampusTripStarted", callback);
  }

  public onTripCompleted(callback: (data: any) => void): void {
    this.hubConnection.on("CampusTripCompleted", callback);
  }
}
```
