namespace TicketSystem.Application.DTOs;

public record AdminStatsDto(
    long TotalRequests,
    int TotalUsers,
    int TotalEvents,
    int TotalSeats,
    int AvailableSeats,
    int ReservedSeats,
    int ConfirmedSeats,
    int ActiveReservations,
    int TicketsSold,
    decimal TotalRevenue,
    long DoubleBookingAttemptsBlocked);
