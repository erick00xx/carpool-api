using CarpoolApi.DTOs;
using CarpoolApi.Shared;

namespace CarpoolApi.Services.Interfaces;

public interface ICampusTripService
{
    // ==========================================
    // FLUJO IDA: CALLE -> U (ToUniversity)
    // ==========================================
    Task<Result<CampusTripPassengerDto>> CreatePassengerRequestAsync(Guid userId, Guid universityId, CreatePassengerRequestDto dto);
    Task<Result<List<NearbyPassengerDto>>> GetNearbyWaitingPassengersAsync(Guid universityId, NearbyPassengerFilterDto filter);
    Task<Result<CampusTripDetailDto>> AcceptPassengerAsync(Guid campusTripPassengerId, Guid driverUserId, Guid universityId);

    // ==========================================
    // FLUJO VUELTA: U -> ZONA/CASA (FromUniversity)
    // ==========================================
    Task<Result<CampusTripDetailDto>> CreateDriverOfferAsync(Guid driverUserId, Guid universityId, CreateDriverOfferDto dto);
    Task<Result<List<AvailableDriverTripDto>>> GetAvailableDriverOffersAsync(Guid universityId);
    Task<Result<CampusTripPassengerDto>> RequestJoinTripAsync(Guid campusTripId, Guid passengerUserId, Guid universityId, JoinTripRequestDto dto);
    Task<Result<bool>> RespondJoinRequestAsync(Guid campusTripId, Guid campusTripPassengerId, Guid driverUserId, RespondJoinRequestDto dto);

    // ==========================================
    // CICLO DE VIDA DEL VIAJE
    // ==========================================
    Task<Result<bool>> StartTripAsync(Guid campusTripId, Guid driverUserId);
    Task<Result<bool>> CompleteTripAsync(Guid campusTripId, Guid driverUserId);

    // ==========================================
    // CANCELACIONES BILATERALES
    // ==========================================
    Task<Result<bool>> PassengerCancelAsync(Guid userId, CancelTripDto dto);
    Task<Result<bool>> DriverCancelTripAsync(Guid campusTripId, Guid driverUserId, CancelTripDto dto);
    Task<Result<bool>> DriverRemovePassengerAsync(Guid campusTripId, Guid campusTripPassengerId, Guid driverUserId, CancelTripDto dto);

    // ==========================================
    // CONSULTA DE ESTADO ACTIVO
    // ==========================================
    Task<Result<MyActiveCampusTripDto>> GetMyActiveTripAsync(Guid userId);

    // ==========================================
    // RASTREO DE UBICACIÓN EN TIEMPO REAL
    // ==========================================
    Task<Result<CampusTripLocationDto>> UpdateTripLocationAsync(Guid campusTripId, Guid driverUserId, UpdateCampusTripLocationDto dto);
    Task<Result<CampusTripLocationDto>> GetTripLocationAsync(Guid campusTripId);

    // ==========================================
    // HISTORIAL, LISTADO ADMIN Y REPORTES
    // ==========================================
    Task<PagedResult<IEnumerable<CampusTripListDto>>> GetCampusTripsAsync(CampusTripFilterDto filter);
    Task<Result<CampusTripDetailDto>> GetCampusTripDetailAsync(Guid campusTripId);
    Task<PagedResult<IEnumerable<UserCampusTripHistoryItemDto>>> GetUserCampusTripHistoryAsync(Guid userId, UserCampusTripHistoryFilterDto filter);
    Task<Result<CampusTripDetailDto>> GetUserCampusTripHistoryDetailAsync(Guid userId, Guid campusTripId);
    Task<Result<CampusTripReportDto>> GetCampusTripsReportAsync(CampusTripReportFilterDto filter);
}
