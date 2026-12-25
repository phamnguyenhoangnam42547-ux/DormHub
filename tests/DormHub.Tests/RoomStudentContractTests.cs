using DormHub.Application.Dtos;
using DormHub.Domain;
using DormHub.Domain.Common;
using Xunit;

namespace DormHub.Tests;

public class RoomStudentContractTests
{
    private readonly TestFixture _f = new();

    [Fact]
    public async Task CreateContract_FullOrMaintenanceRoom_IsRejected_AndVacancyFreesOnTermination()
    {
        var room = await _f.AddRoomAsync(capacity: 2, number: "A101");
        var maintenanceRoom = await _f.AddRoomAsync(capacity: 2, number: "A102");
        await _f.Rooms.UpdateAsync(maintenanceRoom.Id, new UpdateRoomRequest(null, RoomStatus.Maintenance));

        var s1 = await _f.AddStudentAsync("SV101");
        var s2 = await _f.AddStudentAsync("SV102");
        var s3 = await _f.AddStudentAsync("SV103");

        var c1 = await _f.AssignAsync(s1.Id, room.Id);
        await _f.AssignAsync(s2.Id, room.Id);

        var fullEx = await Assert.ThrowsAsync<BusinessRuleException>(() => _f.AssignAsync(s3.Id, room.Id));
        Assert.Contains("full", fullEx.Message);

        var maintEx = await Assert.ThrowsAsync<BusinessRuleException>(() => _f.AssignAsync(s3.Id, maintenanceRoom.Id));
        Assert.Contains("maintenance", maintEx.Message);

        // Terminating one resident frees a bed for the third student.
        await _f.Contracts.TerminateAsync(c1.Id);
        var c3 = await _f.AssignAsync(s3.Id, room.Id);
        Assert.Equal(ContractStatus.Active, c3.Status);
        Assert.Equal(2, (await _f.Rooms.GetAsync(room.Id)).Occupied);
    }

    [Fact]
    public async Task CreateContract_StudentWithActiveContract_IsRejected_SameOrDifferentRoom()
    {
        var room1 = await _f.AddRoomAsync(capacity: 2, number: "B101");
        var room2 = await _f.AddRoomAsync(capacity: 2, number: "B102");
        var student = await _f.AddStudentAsync("SV201");

        await _f.AssignAsync(student.Id, room1.Id);

        var exSame = await Assert.ThrowsAsync<BusinessRuleException>(() => _f.AssignAsync(student.Id, room1.Id));
        Assert.Contains("already has an active contract", exSame.Message);

        var exOther = await Assert.ThrowsAsync<BusinessRuleException>(() => _f.AssignAsync(student.Id, room2.Id));
        Assert.Contains("already has an active contract", exOther.Message);
    }

    [Fact]
    public async Task CreateContract_WhenPreviousContractIsOverdueButStillActive_MarksOldExpiredAndCreatesNew()
    {
        var room1 = await _f.AddRoomAsync(capacity: 1, number: "C101");
        var room2 = await _f.AddRoomAsync(capacity: 1, number: "C102");
        var student = await _f.AddStudentAsync("SV301");

        var first = await _f.AssignAsync(student.Id, room1.Id, months: 2);

        // Advance clock past EndDate without running ContractExpiryWorker first.
        _f.Clock.UtcNow = _f.Clock.UtcNow.AddMonths(3);

        var second = await _f.AssignAsync(student.Id, room2.Id, months: 4);

        var oldEntity = await _f.Contracts.GetAsync(first.Id);
        Assert.Equal(ContractStatus.Expired, oldEntity.Status);
        Assert.Equal(ContractStatus.Active, second.Status);
        Assert.Equal(room2.Id, second.RoomId);

        // Invariant required by PostgreSQL filtered unique index ("Status" = 'Active' on StudentId).
        var activeCount = _f.Db.Contracts.Count(c => c.StudentId == student.Id && c.Status == ContractStatus.Active);
        Assert.Equal(1, activeCount);
        Assert.Equal(0, (await _f.Rooms.GetAsync(room1.Id)).Occupied);
        Assert.Equal(1, (await _f.Rooms.GetAsync(room2.Id)).Occupied);
    }

    [Fact]
    public async Task RenewContract_ActiveValidExtends_InvalidOrInactiveOrOverdueThrows()
    {
        var room = await _f.AddRoomAsync(capacity: 2, number: "D101");
        var s1 = await _f.AddStudentAsync("SV401");
        var s2 = await _f.AddStudentAsync("SV402");

        var active = await _f.AssignAsync(s1.Id, room.Id, months: 2);
        var extendedEnd = active.EndDate.AddMonths(2);
        var renewed = await _f.Contracts.RenewAsync(active.Id, new RenewContractRequest(extendedEnd));
        Assert.Equal(extendedEnd, renewed.EndDate);

        // Cannot renew to same or earlier date.
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _f.Contracts.RenewAsync(active.Id, new RenewContractRequest(extendedEnd)));

        // Terminated contract cannot be renewed.
        await _f.Contracts.TerminateAsync(active.Id);
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _f.Contracts.RenewAsync(active.Id, new RenewContractRequest(extendedEnd.AddMonths(1))));

        // Overdue Active contract (before worker runs) is marked Expired and rejected on renew.
        var overdue = await _f.AssignAsync(s2.Id, room.Id, months: 2);
        _f.Clock.UtcNow = _f.Clock.UtcNow.AddMonths(3);
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _f.Contracts.RenewAsync(overdue.Id, new RenewContractRequest(_f.Today.AddMonths(2))));
        Assert.Equal(ContractStatus.Expired, (await _f.Contracts.GetAsync(overdue.Id)).Status);
    }

    [Fact]
    public async Task TerminateAndExpireOverdue_HandleBoundariesAndIdempotency()
    {
        var room = await _f.AddRoomAsync(capacity: 3, number: "E101");
        var s1 = await _f.AddStudentAsync("SV501");
        var s2 = await _f.AddStudentAsync("SV502");
        var s3 = await _f.AddStudentAsync("SV503");

        var c1 = await _f.AssignAsync(s1.Id, room.Id, months: 1);
        var c2 = await _f.AssignAsync(s2.Id, room.Id, months: 3);
        var c3 = await _f.AssignAsync(s3.Id, room.Id, months: 1);

        var terminated = await _f.Contracts.TerminateAsync(c3.Id);
        Assert.Equal(ContractStatus.Terminated, terminated.Status);
        Assert.Equal(_f.Today, terminated.TerminatedOn);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _f.Contracts.TerminateAsync(c3.Id));

        // Move clock to the exact EndDate of c1: still in effect today, should not expire yet.
        var c1Days = c1.EndDate.DayNumber - _f.Today.DayNumber;
        _f.Clock.UtcNow = _f.Clock.UtcNow.AddDays(c1Days);
        Assert.Equal(0, await _f.Contracts.ExpireOverdueAsync());
        Assert.Equal(ContractStatus.Active, (await _f.Contracts.GetAsync(c1.Id)).Status);

        // One day past c1.EndDate: c1 expires, c2 stays Active, c3 stays Terminated.
        _f.Clock.UtcNow = _f.Clock.UtcNow.AddDays(1);
        Assert.Equal(1, await _f.Contracts.ExpireOverdueAsync());
        Assert.Equal(ContractStatus.Expired, (await _f.Contracts.GetAsync(c1.Id)).Status);
        Assert.Equal(ContractStatus.Active, (await _f.Contracts.GetAsync(c2.Id)).Status);
        Assert.Equal(ContractStatus.Terminated, (await _f.Contracts.GetAsync(c3.Id)).Status);
        Assert.Equal(1, (await _f.Rooms.GetAsync(room.Id)).Occupied);

        // Running worker again is idempotent.
        Assert.Equal(0, await _f.Contracts.ExpireOverdueAsync());
    }

    [Fact]
    public async Task BuildingAndRoom_DuplicateBuildingIsRejected_AndVacancyFilterWorks()
    {
        var b = await _f.Rooms.CreateBuildingAsync(new CreateBuildingRequest("Block K", "Campus"));
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _f.Rooms.CreateBuildingAsync(new CreateBuildingRequest(" Block K ", "Other")));

        var r1 = await _f.Rooms.CreateRoomAsync(new CreateRoomRequest(b.Id, "K101", 1, 350_000m));
        var r2 = await _f.Rooms.CreateRoomAsync(new CreateRoomRequest(b.Id, "K102", 2, 350_000m));
        var student = await _f.AddStudentAsync("SV601");

        await _f.AssignAsync(student.Id, r1.Id, months: 1);
        var vacant = await _f.Rooms.ListAsync(onlyWithVacancy: true, buildingId: b.Id);
        Assert.Single(vacant);
        Assert.Equal(r2.Id, vacant[0].Id);

        // Once student's contract expires, r1 becomes vacant again.
        _f.Clock.UtcNow = _f.Clock.UtcNow.AddMonths(2);
        var vacantAfterExpiry = await _f.Rooms.ListAsync(onlyWithVacancy: true, buildingId: b.Id);
        Assert.Equal(2, vacantAfterExpiry.Count);
    }
}
