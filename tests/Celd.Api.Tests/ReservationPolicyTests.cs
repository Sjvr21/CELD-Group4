using System.Net;
using System.Net.Http.Json;
using Celd.Api.Domain;
using Celd.Api.Features.Reservations;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Celd.Api.Tests;

public sealed class ReservationPolicyTests
{
    private static async Task<int[]> Items(TestApp app)
    {
        await using var db = app.Database();
        return await db.EquipmentItems.OrderBy(x => x.Id).Select(x => x.Id).ToArrayAsync();
    }
    private static async Task<ReservationQueries.ReservationDto> Reserve(HttpClient student, int item)
    {
        var result = await TestApp.Post(student, "/api/reservations", new { equipmentId = item });
        Assert.Equal(HttpStatusCode.Created, result.StatusCode);
        return (await result.Content.ReadFromJsonAsync<ReservationQueries.ReservationDto>())!;
    }
    private static async Task Age(TestApp app, int id)
    {
        await using var db = app.Database();
        await db.Reservations.Where(x => x.Id == id).ExecuteUpdateAsync(s => s.SetProperty(x => x.CreatedUtc, DateTime.UtcNow.AddDays(-4)));
    }

    [Fact]
    public async Task CR001_Quota_counts_checked_out_and_cancel_return_release_slots()
    {
        using var app = new TestApp(); using var student = await app.Student1(); using var staff = await app.Staff();
        var items = await Items(app);
        var first = await Reserve(student, items[0]);
        var second = await Reserve(student, items[1]);
        await Reserve(student, items[2]);
        Assert.Equal(first.CreatedUtc.AddDays(3), first.PickupDeadlineUtc);
        Assert.Equal(HttpStatusCode.OK, (await TestApp.Post(staff, $"/api/staff/reservations/{first.Id}/pickup")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await TestApp.Post(student, "/api/reservations", new { equipmentId = items[3] })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await TestApp.Post(student, $"/api/reservations/{second.Id}/cancel")).StatusCode);
        await Reserve(student, items[3]);
        Assert.Equal(HttpStatusCode.OK, (await TestApp.Post(staff, $"/api/staff/reservations/{first.Id}/return")).StatusCode);
        await Reserve(student, items[4]);
    }

    [Fact]
    public async Task CR001_Concurrent_distinct_items_cannot_exceed_student_quota()
    {
        using var app = new TestApp(); using var first = await app.Student1(); using var second = await app.Student1();
        var items = await Items(app);
        await Reserve(first, items[0]); await Reserve(first, items[1]);
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var bothReady = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var ready = 0;
        async Task<HttpResponseMessage> Fire(HttpClient client, int item)
        {
            var csrf = await client.GetFromJsonAsync<TestApp.TokenResponse>("/api/auth/csrf");
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/reservations") { Content = JsonContent.Create(new { equipmentId = item }) };
            request.Headers.Add("X-CSRF-TOKEN", csrf!.RequestToken);
            if (Interlocked.Increment(ref ready) == 2) bothReady.SetResult(true);
            await gate.Task;
            return await client.SendAsync(request);
        }
        var a = Fire(first, items[2]); var b = Fire(second, items[3]); await bothReady.Task; gate.SetResult(true);
        var results = await Task.WhenAll(a, b);
        Assert.Single(results, x => x.StatusCode == HttpStatusCode.Created);
        Assert.Single(results, x => x.StatusCode == HttpStatusCode.Conflict);
        await using var db = app.Database();
        Assert.Equal(3, await db.Reservations.CountAsync(x => x.Status == Statuses.Reserved));
        Assert.Equal(3, await db.HistoryEvents.CountAsync());
    }

    [Fact]
    public async Task CR001_Deadline_boundary_expiration_is_atomic_and_idempotent()
    {
        using var app = new TestApp(); using var student = await app.Student1();
        var item = (await Items(app))[0]; var record = await Reserve(student, item);
        await using (var db = app.Database())
        {
            await using var tx = await ReservationPolicy.Begin(db);
            await ReservationPolicy.Expire(db, record.PickupDeadlineUtc.AddTicks(-1));
            Assert.Equal(Statuses.Reserved, (await db.Reservations.FindAsync(record.Id))!.Status);
            await ReservationPolicy.Expire(db, record.PickupDeadlineUtc);
            await ReservationPolicy.Expire(db, record.PickupDeadlineUtc.AddHours(1));
            await tx.CommitAsync();
        }
        await using (var db = app.Database())
        {
            var row = await db.Reservations.FindAsync(record.Id);
            Assert.Equal(Statuses.Cancelled, row!.Status); Assert.Equal(2, row.Version);
            var events = await db.HistoryEvents.Include(x => x.Actor).Where(x => x.ReservationId == record.Id).ToListAsync();
            Assert.Equal(2, events.Count);
            var expired = Assert.Single(events, x => x.EventType == "Expired");
            Assert.Equal("System (reservation expiration)", expired.Actor.DisplayName);
        }
        await Reserve(student, item);
        var login = await TestApp.Post(student, "/api/auth/login", new { email = "SYSTEM-EXPIRATION@CELD.INVALID", password = "not-an-interactive-account" });
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    [Fact]
    public async Task CR001_Expired_pickup_rejected_checked_out_never_expires()
    {
        using var app = new TestApp(); using var student = await app.Student1(); using var staff = await app.Staff();
        var items = await Items(app);
        var waiting = await Reserve(student, items[0]); var borrowed = await Reserve(student, items[1]);
        await TestApp.Post(staff, $"/api/staff/reservations/{borrowed.Id}/pickup");
        await Age(app, waiting.Id); await Age(app, borrowed.Id);
        Assert.Equal(HttpStatusCode.Conflict, (await TestApp.Post(staff, $"/api/staff/reservations/{waiting.Id}/pickup")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await student.GetAsync("/api/equipment")).StatusCode);
        await using var db = app.Database();
        Assert.Equal(Statuses.Cancelled, (await db.Reservations.FindAsync(waiting.Id))!.Status);
        Assert.Equal(Statuses.CheckedOut, (await db.Reservations.FindAsync(borrowed.Id))!.Status);
        Assert.Equal(1, await db.HistoryEvents.CountAsync(x => x.EventType == "Expired"));
    }

    [Fact]
    public async Task CR001_Failed_expiration_history_rolls_back_all_changes()
    {
        using var app = new TestApp(); using var student = await app.Student1();
        var record = await Reserve(student, (await Items(app))[0]); await Age(app, record.Id);
        await app.FailHistoryWrites();
        Assert.False((await student.GetAsync("/api/equipment")).IsSuccessStatusCode);
        await using var db = app.Database();
        var row = await db.Reservations.FindAsync(record.Id);
        Assert.Equal(Statuses.Reserved, row!.Status); Assert.Equal(1, row.Version);
        Assert.Equal(1, await db.HistoryEvents.CountAsync());
        Assert.False(await db.UserAccounts.AnyAsync(x => x.EmailNormalized == "SYSTEM-EXPIRATION@CELD.INVALID"));
    }
    [Fact]
    public async Task CR001_Expiration_releases_quota_and_does_not_affect_other_students()
    {
        using var app = new TestApp(); using var student = await app.Student1(); using var other = await app.Student2();
        var items = await Items(app);
        var old = await Reserve(student, items[0]);
        await Reserve(student, items[1]); await Reserve(student, items[2]);
        await Reserve(other, items[3]); // quota is per student, not global
        await Age(app, old.Id);
        await Reserve(student, items[4]); // expire before checking quota
        await using var db = app.Database();
        Assert.Equal(Statuses.Cancelled, (await db.Reservations.FindAsync(old.Id))!.Status);
        Assert.Equal(4, await db.Reservations.CountAsync(x => x.Status == Statuses.Reserved));
    }

    [Fact]
    public async Task CR001_Concurrent_expiry_and_pickup_record_only_one_expiration()
    {
        using var app = new TestApp(); using var student = await app.Student1(); using var staff = await app.Staff();
        var row = await Reserve(student, (await Items(app))[0]); await Age(app, row.Id);
        var csrf = await staff.GetFromJsonAsync<TestApp.TokenResponse>("/api/auth/csrf");
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/staff/reservations/{row.Id}/pickup") { Content = JsonContent.Create(new { }) };
        request.Headers.Add("X-CSRF-TOKEN", csrf!.RequestToken);
        var get = student.GetAsync("/api/equipment"); var pickup = staff.SendAsync(request);
        await Task.WhenAll(get, pickup);
        Assert.Equal(HttpStatusCode.Conflict, (await pickup).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await get).StatusCode);
        await using var db = app.Database();
        Assert.Equal(Statuses.Cancelled, (await db.Reservations.FindAsync(row.Id))!.Status);
        Assert.Equal(2, await db.HistoryEvents.CountAsync(x => x.ReservationId == row.Id));
        Assert.Equal(1, await db.HistoryEvents.CountAsync(x => x.ReservationId == row.Id && x.EventType == "Expired"));
    }

}
