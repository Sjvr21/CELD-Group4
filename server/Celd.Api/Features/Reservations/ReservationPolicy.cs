using Celd.Api.Data;
using Celd.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.AspNetCore.Identity;

namespace Celd.Api.Features.Reservations;

// CR-001: approved 2026-12-04. No scheduler or schema changes required.
public static class ReservationPolicy
{
    public const int MaximumActive = 3;
    public const int PickupDays = 3;
    public static DateTime PickupDeadline(DateTime createdUtc) => createdUtc.AddDays(PickupDays);

    public static async Task<IDbContextTransaction> Begin(CeldDbContext db)
    {
        var tx = await db.Database.BeginTransactionAsync();
        try
        {
            // Cross-process serialization, not an in-memory lock. All reservation writers
            // acquire this BEFORE reading. Conservative global lock for this small app.
            if (db.Database.IsNpgsql())
                await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(34020401)");
            else
                await db.Database.ExecuteSqlRawAsync("UPDATE UserAccounts SET DisplayName = DisplayName WHERE Id = (SELECT MIN(Id) FROM UserAccounts)");
            return tx;
        }
        catch { await tx.DisposeAsync(); throw; }
    }

    public static async Task Expire(CeldDbContext db, DateTime now)
    {
        var cutoff = now.AddDays(-PickupDays);
        var expired = await db.Reservations.Where(x => x.Status == Statuses.Reserved && x.CreatedUtc <= cutoff).ToListAsync();
        if (expired.Count == 0) return;
        // Dedicated non-interactive audit identity, never impersonate the borrower/staff.
        const string email = "SYSTEM-EXPIRATION@CELD.INVALID";
        var actor = await db.UserAccounts.SingleOrDefaultAsync(x => x.EmailNormalized == email);
        if (actor is null)
        {
            actor = new UserAccount { EmailNormalized = email, DisplayName = "System (reservation expiration)", Role = Roles.Staff };
            actor.PasswordHash = new PasswordHasher<UserAccount>().HashPassword(actor, Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(64)));
            db.UserAccounts.Add(actor);
        }
        foreach (var record in expired)
        {
            record.Status = Statuses.Cancelled;
            record.Version++;
            record.HistoryEvents.Add(new HistoryEvent { Actor = actor, EventType = "Expired", ResultingStatus = Statuses.Cancelled, OccurredUtc = now });
        }
        // Caller owns transaction: cancellation and history are atomic, including actor creation.
        await db.SaveChangesAsync();
    }

    public static async Task Refresh(CeldDbContext db)
    {
        // Cheap read for the common case; recheck under lock before applying changes.
        var cutoff = DateTime.UtcNow.AddDays(-PickupDays);
        if (!await db.Reservations.AnyAsync(x => x.Status == Statuses.Reserved && x.CreatedUtc <= cutoff)) return;
        await using var tx = await Begin(db);
        await Expire(db, DateTime.UtcNow);
        await tx.CommitAsync();
    }
}
