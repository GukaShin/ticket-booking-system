using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;
using TicketSystem.Application.Common.Interfaces;
using TicketSystem.Domain.Enums;

namespace TicketSystem.Infrastructure.Persistence;

/// <summary>
/// Implements the race-safe seat transitions using single conditional SQL statements.
/// Rows-affected = 1 is the authoritative signal that the caller won the race.
/// </summary>
public class SeatRepository : ISeatRepository
{
    private readonly ApplicationDbContext _db;

    public SeatRepository(ApplicationDbContext db) => _db = db;

    public async Task<bool> TryReserveAsync(Guid seatId, Guid userId, DateTimeOffset reservedUntil, CancellationToken ct = default)
    {
        // Available, OR a stale reservation whose hold already elapsed (defensive if sweeper lags).
        const string sql = """
            UPDATE "Seats"
            SET "Status" = @reserved, "ReservedByUserId" = @userId, "ReservedUntil" = @until
            WHERE "Id" = @seatId
              AND ("Status" = @available OR ("Status" = @reserved AND "ReservedUntil" < @now));
            """;

        var now = DateTimeOffset.UtcNow;
        var affected = await _db.Database.ExecuteSqlRawAsync(sql,
            new[]
            {
                new NpgsqlParameter("reserved", (int)SeatStatus.Reserved),
                new NpgsqlParameter("available", (object)(int)SeatStatus.Available),
                new NpgsqlParameter("userId", userId),
                new NpgsqlParameter("until", (object)reservedUntil),
                new NpgsqlParameter("now", (object)now),
                new NpgsqlParameter("seatId", seatId)
            }, ct);

        return affected == 1;
    }

    public async Task<bool> TryConfirmAsync(Guid seatId, Guid userId, CancellationToken ct = default)
    {
        const string sql = """
            UPDATE "Seats"
            SET "Status" = @confirmed
            WHERE "Id" = @seatId AND "Status" = @reserved AND "ReservedByUserId" = @userId;
            """;

        var affected = await _db.Database.ExecuteSqlRawAsync(sql,
            new[]
            {
                new NpgsqlParameter("confirmed", (int)SeatStatus.Confirmed),
                new NpgsqlParameter("reserved", (int)SeatStatus.Reserved),
                new NpgsqlParameter("seatId", seatId),
                new NpgsqlParameter("userId", userId)
            }, ct);

        return affected == 1;
    }

    public async Task<bool> ReleaseAsync(Guid seatId, CancellationToken ct = default)
    {
        const string sql = """
            UPDATE "Seats"
            SET "Status" = @available, "ReservedByUserId" = NULL, "ReservedUntil" = NULL
            WHERE "Id" = @seatId AND "Status" = @reserved;
            """;

        var affected = await _db.Database.ExecuteSqlRawAsync(sql,
            new[]
            {
                new NpgsqlParameter("available", (object)(int)SeatStatus.Available),
                new NpgsqlParameter("reserved", (int)SeatStatus.Reserved),
                new NpgsqlParameter("seatId", seatId)
            }, ct);

        return affected == 1;
    }

    public async Task<IReadOnlyList<ReleasedSeat>> ReleaseExpiredAsync(DateTimeOffset now, CancellationToken ct = default)
    {
        var released = new List<ReleasedSeat>();

        var conn = (NpgsqlConnection)_db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync(ct);

        // Atomically release expired holds and return which seats changed (for SignalR notifications).
        const string releaseSql = """
            UPDATE "Seats"
            SET "Status" = @available, "ReservedByUserId" = NULL, "ReservedUntil" = NULL
            WHERE "Status" = @reserved AND "ReservedUntil" < @now
            RETURNING "Id", "EventId";
            """;

        await using (var cmd = new NpgsqlCommand(releaseSql, conn))
        {
            cmd.Parameters.AddWithValue("available", (int)SeatStatus.Available);
            cmd.Parameters.AddWithValue("reserved", (int)SeatStatus.Reserved);
            cmd.Parameters.AddWithValue("now", NpgsqlDbType.TimestampTz, now);

            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
                released.Add(new ReleasedSeat(reader.GetGuid(0), reader.GetGuid(1)));
        }

        // Mark the corresponding reservations as expired.
        const string expireSql = """
            UPDATE "Reservations"
            SET "Status" = @expired
            WHERE "Status" = @active AND "ExpiresAt" < @now;
            """;

        await using (var cmd = new NpgsqlCommand(expireSql, conn))
        {
            cmd.Parameters.AddWithValue("expired", (int)ReservationStatus.Expired);
            cmd.Parameters.AddWithValue("active", (int)ReservationStatus.Active);
            cmd.Parameters.AddWithValue("now", NpgsqlDbType.TimestampTz, now);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        return released;
    }
}
