using CarpoolApi.DTOs;
using CarpoolApi.Shared;

namespace CarpoolApi.Services;

public interface IRideSearchService
{
    Task<Result<RideSearchResponse>> SearchRidesAsync(RideSearchDto request, Guid userId, Guid universityId);
    Task<Result<List<RidesNearbyResponse>>> GetRidesNearbyAsync(RideSearchDto request, Guid userId);
    Task<Result<bool>> LeaveRideAsync(Guid userId);
    // Funcion para el chofer, donde podrá elegir a que ride unirse y se le asignará a esa ride.
    Task<Result<bool>> JoinRideAsDriverAsync(Guid rideId, Guid userId);


    //Funcion para pruebas, setea a todos los rides como completados.
    Task<Result<bool>> CompleteAllRidesAsync();

    Task<Result<bool>> DriverArrivedAsync(Guid userId);
    Task<Result<bool>> ConfirmPassengerBoardingAsync(Guid userId);
    Task<Result<bool>> StartTripAsync(Guid userId);
    Task<Result<bool>> CompleteTripAsync(Guid userId);
    Task<Result<bool>> CloseRideAndSearchDriverAsync(Guid userId);
    Task<Result<bool>> ConfirmPassengerBoardingByDriverAsync(Guid passengerUserId, Guid driverUserId);

    // Flujo de pasajero preparado/listo para búsqueda anticipada de chofer
    Task<Result<PassengerReadyResponseDto>> SetPassengerReadyAsync(Guid userId);
    Task<Result<PassengerReadyResponseDto>> SetPassengerUnreadyAsync(Guid userId);

    // Rastreo de ubicación del vehículo en tiempo real
    Task<Result<RideLocationDto>> UpdateRideLocationAsync(Guid driverUserId, Guid? rideId, UpdateRideLocationDto dto);
    Task<Result<RideLocationDto>> GetRideLocationAsync(Guid rideId);
}