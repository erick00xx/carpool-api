namespace CarpoolApi.Models;

public enum CampusTripStatus
{
    Open = 1,         // Abierto / Buscando (pasajeros o conductor según la dirección)
    InProgress = 2,   // Conductor en ruta / pasajeros a bordo
    Completed = 3,    // Llegaron a destino
    Cancelled = 4     // Cancelado
}

public enum CampusTripPassengerStatus
{
    Waiting = 1,      // Esperando que un conductor lo acepte
    Accepted = 2,     // Conductor lo aceptó en su auto
    Rejected = 3,     // Conductor rechazó la solicitud (FromUniversity)
    Cancelled = 4,    // Pasajero canceló su solicitud o fue retirado
    Completed = 5     // Pasajero llegó a su destino
}
