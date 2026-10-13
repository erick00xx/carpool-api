namespace CarpoolApi.Models;

public enum RidePassengerStatus
{
    Unknown = 0,
    Joined = 1, //Entró a la ride
    Cancelled = 2, //Canceló o abandonó la ride
    Boarded = 3, // Subió al vehículo porque el vehiculo llegó al paradero de origen y el pasajero confirmó su abordaje
    DroppedOff = 4, // LLegó a su destino y se bajó del vehículo
    Ready = 5 // Pasajero listo/preparado para salir y buscar chofer
}