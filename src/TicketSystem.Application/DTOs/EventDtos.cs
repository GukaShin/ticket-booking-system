using TicketSystem.Domain.Enums;

namespace TicketSystem.Application.DTOs;

public record EventDto(
    Guid Id,
    string Name,
    string Description,
    string Venue,
    string? ImageUrl,
    DateTimeOffset StartsAt,
    int TotalSeats,
    int AvailableSeats);

public record SeatDto(
    Guid Id,
    string Section,
    string Row,
    int Number,
    decimal Price,
    SeatStatus Status,
    DateTimeOffset? ReservedUntil);

public record EventDetailDto(
    Guid Id,
    string Name,
    string Description,
    string Venue,
    string? ImageUrl,
    DateTimeOffset StartsAt,
    IReadOnlyList<SeatDto> Seats);

public record CreateEventRequest(
    string Name,
    string Description,
    string Venue,
    string? ImageUrl,
    DateTimeOffset StartsAt,
    int Sections,
    int RowsPerSection,
    int SeatsPerRow,
    decimal BasePrice);
