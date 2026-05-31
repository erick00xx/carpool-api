namespace CarpoolApi.Models;

public enum RideStatus
{
    Unknown = 0,
    WaitingForPassengers = 1,
    SearchingDriver = 2,
    DriverAssigned = 3,
    InProgress = 4,
    Completed = 5,
    Cancelled = 6
}