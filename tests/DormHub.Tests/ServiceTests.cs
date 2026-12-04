using Xunit;
using DormHub.Application.Dtos;
using DormHub.Domain;
using DormHub.Domain.Common;
using DormHub.Infrastructure.Persistence;

namespace DormHub.Tests;

public class ContractServiceTests
{
    private readonly TestFixture _f = new();

    [Fact]
    public async Task Create_AssignsStudentToRoom()
    {
        var room = await _f.AddRoomAsync(2);
        var student = await _f.AddStudentAsync("SV001");

        var contract = await _f.AssignAsync(student.Id, room.Id);

        Assert.Equal(ContractStatus.Active, contract.Status);
        Assert.Equal("SV001", contract.StudentCode);
        var roomDto = await _f.Rooms.GetAsync(room.Id);
        Assert.Equal(1, roomDto.Occupied);
    }

    [Fact]
    public async Task Create_StudentWithActiveContract_IsRejected()
    {
        var room1 = await _f.AddRoomAsync(2, number: "A101");
        var room2 = await _f.AddRoomAsync(2, number: "A102");
        var student = await _f.AddStudentAsync("SV001");
        await _f.AssignAsync(student.Id, room1.Id);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _f.AssignAsync(student.Id, room2.Id));
        Assert.Contains("already has an active contract", ex.Message);
    }

    [Fact]
    public async Task Create_FullRoom_IsRejected()
    {
        var room = await _f.AddRoomAsync(1);
        var a = await _f.AddStudentAsync("SV001");
        var b = await _f.AddStudentAsync("SV002");
        await _f.AssignAsync(a.Id, room.Id);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _f.AssignAsync(b.Id, room.Id));
        Assert.Contains("full", ex.Message);
    }

    [Fact]
    public async Task Create_AfterTermination_StudentCanMoveToAnotherRoom()
    {
        var room1 = await _f.AddRoomAsync(1, number: "A101");
        var room2 = await _f.AddRoomAsync(1, number: "A102");
        var student = await _f.AddStudentAsync("SV001");
        var first = await _f.AssignAsync(student.Id, room1.Id);

        await _f.Contracts.TerminateAsync(first.Id);
        var second = await _f.AssignAsync(student.Id, room2.Id);

        Assert.Equal(room2.Id, second.RoomId);
        Assert.Equal(0, (await _f.Rooms.GetAsync(room1.Id)).Occupied);
    }

    [Fact]
    public async Task Create_UnknownStudentOrRoom_ThrowsNotFound()
    {
        var room = await _f.AddRoomAsync();
        var student = await _f.AddStudentAsync("SV001");
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _f.Contracts.CreateAsync(new CreateContractRequest(Guid.NewGuid(), room.Id, _f.Today, _f.Today.AddMonths(3))));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _f.Contracts.CreateAsync(new CreateContractRequest(student.Id, Guid.NewGuid(), _f.Today, _f.Today.AddMonths(3))));
    }

    [Fact]
    public async Task Renew_ExtendsContract()
    {
        var room = await _f.AddRoomAsync();
        var student = await _f.AddStudentAsync("SV001");
        var contract = await _f.AssignAsync(student.Id, room.Id, 3);

        var renewed = await _f.Contracts.RenewAsync(contract.Id, new RenewContractRequest(contract.EndDate.AddMonths(3)));
        Assert.Equal(contract.EndDate.AddMonths(3), renewed.EndDate);
    }

    [Fact]
    public async Task List_FiltersByStatusAndStudent()
    {
        var room = await _f.AddRoomAsync(2);
        var a = await _f.AddStudentAsync("SV001");
        var b = await _f.AddStudentAsync("SV002");
        var ca = await _f.AssignAsync(a.Id, room.Id);
        await _f.AssignAsync(b.Id, room.Id);
        await _f.Contracts.TerminateAsync(ca.Id);

        Assert.Single(await _f.Contracts.ListAsync(ContractStatus.Active, null));
        Assert.Single(await _f.Contracts.ListAsync(null, a.Id));
        Assert.Equal(2, (await _f.Contracts.ListAsync(null, null)).Count);
    }

    [Fact]
    public async Task ExpireOverdue_MarksPastContractsExpired_AndFreesBed()
    {
        var room = await _f.AddRoomAsync(1);
        var student = await _f.AddStudentAsync("SV001");
        await _f.AssignAsync(student.Id, room.Id, 2);

        _f.Clock.UtcNow = _f.Clock.UtcNow.AddMonths(3);

        Assert.Equal(1, await _f.Contracts.ExpireOverdueAsync());
        Assert.Equal(0, (await _f.Rooms.GetAsync(room.Id)).Occupied);
        Assert.Equal(0, await _f.Contracts.ExpireOverdueAsync());
    }

    [Fact]
    public async Task QrToken_StudentCannotReadSomeoneElsesQr()
    {
        var room = await _f.AddRoomAsync(2);
        var a = await _f.AddStudentAsync("SV001");
        var b = await _f.AddStudentAsync("SV002");
        var contract = await _f.AssignAsync(a.Id, room.Id);

        await Assert.ThrowsAsync<ForbiddenException>(() => _f.Contracts.GetQrTokenAsync(contract.Id, b.Id));
        var own = await _f.Contracts.GetQrTokenAsync(contract.Id, a.Id);
        Assert.False(string.IsNullOrEmpty(own.Token));
        Assert.NotEmpty(await _f.Contracts.GetQrPngAsync(contract.Id, a.Id));
    }

    [Fact]
    public async Task QrToken_NotIssuedForTerminatedContract()
    {
        var room = await _f.AddRoomAsync();
        var a = await _f.AddStudentAsync("SV001");
        var contract = await _f.AssignAsync(a.Id, room.Id);
        await _f.Contracts.TerminateAsync(contract.Id);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _f.Contracts.GetQrTokenAsync(contract.Id, null));
    }
}

public class RoomServiceTests
{
    private readonly TestFixture _f = new();

    [Fact]
    public async Task CreateRoom_DuplicateNumberInBuilding_IsRejected()
    {
        var building = await _f.Rooms.CreateBuildingAsync(new CreateBuildingRequest("Block C", null));
        await _f.Rooms.CreateRoomAsync(new CreateRoomRequest(building.Id, "C101", 4, 250_000));
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _f.Rooms.CreateRoomAsync(new CreateRoomRequest(building.Id, "C101", 4, 250_000)));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _f.Rooms.CreateRoomAsync(new CreateRoomRequest(Guid.NewGuid(), "X1", 4, 1)));
    }

    [Fact]
    public async Task List_OnlyWithVacancy_HidesFullAndMaintenanceRooms()
    {
        var full = await _f.AddRoomAsync(1, number: "A101");
        var open = await _f.AddRoomAsync(2, number: "A102");
        var broken = await _f.AddRoomAsync(2, number: "A103");
        var s = await _f.AddStudentAsync("SV001");
        await _f.AssignAsync(s.Id, full.Id);
        await _f.Rooms.UpdateAsync(broken.Id, new UpdateRoomRequest(null, RoomStatus.Maintenance));

        var rooms = await _f.Rooms.ListAsync(true, null);
        Assert.Single(rooms);
        Assert.Equal(open.Id, rooms[0].Id);
        Assert.Equal(3, (await _f.Rooms.ListAsync(false, null)).Count);
    }

    [Fact]
    public async Task Update_CapacityBelowOccupants_IsRejected()
    {
        var room = await _f.AddRoomAsync(2);
        var a = await _f.AddStudentAsync("SV001");
        var b = await _f.AddStudentAsync("SV002");
        await _f.AssignAsync(a.Id, room.Id);
        await _f.AssignAsync(b.Id, room.Id);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _f.Rooms.UpdateAsync(room.Id, new UpdateRoomRequest(1, null)));
        var ok = await _f.Rooms.UpdateAsync(room.Id, new UpdateRoomRequest(3, null));
        Assert.Equal(3, ok.Capacity);
    }

    [Fact]
    public async Task Get_UnknownRoom_ThrowsNotFound() =>
        await Assert.ThrowsAsync<NotFoundException>(() => _f.Rooms.GetAsync(Guid.NewGuid()));

    [Fact]
    public async Task ListBuildings_ReturnsCreated()
    {
        await _f.Rooms.CreateBuildingAsync(new CreateBuildingRequest("Block Z", "x"));
        Assert.Single(await _f.Rooms.ListBuildingsAsync());
    }
}

public class InvoiceServiceTests
{
    private readonly TestFixture _f = new();

    private async Task<(Guid RoomId, Guid StudentA, Guid StudentB)> TwoResidentsAsync()
    {
        var room = await _f.AddRoomAsync(2, 300_000m);
        var a = await _f.AddStudentAsync("SV001");
        var b = await _f.AddStudentAsync("SV002");
        await _f.AssignAsync(a.Id, room.Id);
        await _f.AssignAsync(b.Id, room.Id);
        return (room.Id, a.Id, b.Id);
    }

    [Fact]
    public async Task Generate_SplitsRoomConsumptionBetweenResidents()
    {
        var (roomId, _, _) = await TwoResidentsAsync();

        var invoices = await _f.Invoices.GenerateForRoomAsync(
            new GenerateInvoicesRequest(roomId, _f.Today.Month, _f.Today.Year, 120, 4));

        Assert.Equal(2, invoices.Count);
        // room: 120 kWh -> 285,000 ; 4 m3 -> 40,000 ; each pays half + room fee
        Assert.All(invoices, i =>
        {
            Assert.Equal(142_500m, i.ElectricAmount);
            Assert.Equal(20_000m, i.WaterAmount);
            Assert.Equal(300_000m, i.RoomFee);
            Assert.Equal(462_500m, i.TotalAmount);
            Assert.Equal(InvoiceStatus.Unpaid, i.Status);
        });
    }

    [Fact]
    public async Task Generate_SecondMonthUsesPreviousReadingAsBaseline()
    {
        var (roomId, _, _) = await TwoResidentsAsync();
        await _f.Invoices.GenerateForRoomAsync(new GenerateInvoicesRequest(roomId, _f.Today.Month, _f.Today.Year, 100, 10));

        var next = _f.Today.AddMonths(1);
        var second = await _f.Invoices.GenerateForRoomAsync(
            new GenerateInvoicesRequest(roomId, next.Month, next.Year, 150, 12));

        Assert.All(second, i => Assert.Equal(25m, i.ElectricKwh)); // (150-100)/2
    }

    [Fact]
    public async Task Generate_DuplicateMonth_IsRejected()
    {
        var (roomId, _, _) = await TwoResidentsAsync();
        var req = new GenerateInvoicesRequest(roomId, _f.Today.Month, _f.Today.Year, 100, 5);
        await _f.Invoices.GenerateForRoomAsync(req);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _f.Invoices.GenerateForRoomAsync(req with { ElectricReading = 200, WaterReading = 9 }));
    }

    [Fact]
    public async Task Generate_ReadingLowerThanPrevious_IsRejected()
    {
        var (roomId, _, _) = await TwoResidentsAsync();
        await _f.Invoices.GenerateForRoomAsync(new GenerateInvoicesRequest(roomId, _f.Today.Month, _f.Today.Year, 100, 10));

        var next = _f.Today.AddMonths(1);
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _f.Invoices.GenerateForRoomAsync(new GenerateInvoicesRequest(roomId, next.Month, next.Year, 90, 11)));
    }

    [Fact]
    public async Task Generate_RoomWithoutResidents_OrBadMonth_IsRejected()
    {
        var empty = await _f.AddRoomAsync(2, number: "A999");
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _f.Invoices.GenerateForRoomAsync(new GenerateInvoicesRequest(empty.Id, _f.Today.Month, _f.Today.Year, 10, 1)));
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _f.Invoices.GenerateForRoomAsync(new GenerateInvoicesRequest(empty.Id, 13, 2026, 10, 1)));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _f.Invoices.GenerateForRoomAsync(new GenerateInvoicesRequest(Guid.NewGuid(), 1, 2026, 10, 1)));
    }

    [Fact]
    public async Task Pay_MarksPaid_AndSecondPaymentIsRejected()
    {
        var (roomId, _, _) = await TwoResidentsAsync();
        var invoices = await _f.Invoices.GenerateForRoomAsync(
            new GenerateInvoicesRequest(roomId, _f.Today.Month, _f.Today.Year, 60, 2));

        var paid = await _f.Invoices.PayAsync(invoices[0].Id);
        Assert.Equal(InvoiceStatus.Paid, paid.Status);
        await Assert.ThrowsAsync<BusinessRuleException>(() => _f.Invoices.PayAsync(invoices[0].Id));
    }

    [Fact]
    public async Task StudentSeesOnlyOwnInvoices()
    {
        var (roomId, a, b) = await TwoResidentsAsync();
        var invoices = await _f.Invoices.GenerateForRoomAsync(
            new GenerateInvoicesRequest(roomId, _f.Today.Month, _f.Today.Year, 60, 2));

        var mine = await _f.Invoices.ListAsync(null, null, null, a);
        Assert.Single(mine);

        var theirs = invoices.Single(i => i.ContractId != mine[0].ContractId);
        await Assert.ThrowsAsync<ForbiddenException>(() => _f.Invoices.GetAsync(theirs.Id, a));
        Assert.Equal(mine[0].Id, (await _f.Invoices.GetAsync(mine[0].Id, a)).Id);
        Assert.Equal(2, (await _f.Invoices.ListAsync(_f.Today.Month, _f.Today.Year, InvoiceStatus.Unpaid, null)).Count);
        await Assert.ThrowsAsync<NotFoundException>(() => _f.Invoices.GetAsync(Guid.NewGuid(), b));
    }
}

public class GateServiceTests
{
    private readonly TestFixture _f = new();

    private async Task<(ContractDto Contract, string Token)> ActiveContractWithTokenAsync()
    {
        var room = await _f.AddRoomAsync();
        var s = await _f.AddStudentAsync("SV001");
        var contract = await _f.AssignAsync(s.Id, room.Id, 3);
        var token = await _f.Contracts.GetQrTokenAsync(contract.Id, s.Id);
        return (contract, token.Token);
    }

    [Fact]
    public async Task Scan_ValidToken_GrantsAccessAndLogs()
    {
        var (_, token) = await ActiveContractWithTokenAsync();

        var result = await _f.Gate.ScanAsync(new GateScanRequest(token));

        Assert.True(result.Granted);
        Assert.Equal("SV001", result.StudentCode);
        var log = Assert.Single(await _f.Gate.RecentLogsAsync(10));
        Assert.True(log.Granted);
    }

    [Fact]
    public async Task Scan_AfterContractEnd_IsDeniedAsExpired()
    {
        var (_, token) = await ActiveContractWithTokenAsync();
        _f.Clock.UtcNow = _f.Clock.UtcNow.AddMonths(4);

        var result = await _f.Gate.ScanAsync(new GateScanRequest(token));

        Assert.False(result.Granted);
        Assert.Contains("expired", result.Reason);
    }

    [Fact]
    public async Task Scan_TerminatedContract_IsDenied()
    {
        var (contract, token) = await ActiveContractWithTokenAsync();
        await _f.Contracts.TerminateAsync(contract.Id);

        var result = await _f.Gate.ScanAsync(new GateScanRequest(token));

        Assert.False(result.Granted);
        Assert.Contains("not in effect", result.Reason);
    }

    [Fact]
    public async Task Scan_TamperedToken_IsDenied()
    {
        var (_, token) = await ActiveContractWithTokenAsync();
        var parts = token.Split('.');
        var forged = parts[0] + "." + new string(parts[1].Reverse().ToArray());

        var result = await _f.Gate.ScanAsync(new GateScanRequest(forged));

        Assert.False(result.Granted);
        Assert.Contains("signature", result.Reason);
    }

    [Theory]
    [InlineData("")]
    [InlineData("garbage")]
    [InlineData("a.b.c")]
    [InlineData("!!!.???")]
    public async Task Scan_MalformedToken_IsDenied(string token)
    {
        var result = await _f.Gate.ScanAsync(new GateScanRequest(token));
        Assert.False(result.Granted);
    }

    [Fact]
    public async Task Scan_ValidSignatureButUnknownContract_IsDenied()
    {
        var token = _f.Qr.Issue(Guid.NewGuid(), _f.Clock.UtcNow.AddDays(1));
        var result = await _f.Gate.ScanAsync(new GateScanRequest(token));
        Assert.False(result.Granted);
        Assert.Contains("does not exist", result.Reason);
    }

    [Fact]
    public async Task QrToken_RoundTrip_AndExpiryBoundary()
    {
        var id = Guid.NewGuid();
        var exp = _f.Clock.UtcNow.AddHours(1);
        var token = _f.Qr.Issue(id, exp);

        var (ok, payload) = _f.Qr.Validate(token, _f.Clock.UtcNow);
        Assert.Equal(DormHub.Application.Abstractions.QrValidationResult.Valid, ok);
        Assert.Equal(id, payload!.ContractId);

        var (late, _) = _f.Qr.Validate(token, exp.AddMinutes(1));
        Assert.Equal(DormHub.Application.Abstractions.QrValidationResult.Expired, late);
        await Task.CompletedTask;
    }
}

public class AuthAndStudentServiceTests
{
    private readonly TestFixture _f = new();

    [Fact]
    public async Task Login_ValidCredentials_ReturnsTokenAndRole()
    {
        await _f.Students.CreateAsync(new CreateStudentRequest("SV001", "An", null, null, "secret1"));

        var res = await _f.Auth.LoginAsync(new LoginRequest("SV001", "secret1"));

        Assert.Equal("Student", res.Role);
        Assert.False(string.IsNullOrEmpty(res.AccessToken));
        Assert.NotNull(res.StudentId);
    }

    [Fact]
    public async Task Login_WrongPasswordOrUnknownUser_Throws()
    {
        await _f.Students.CreateAsync(new CreateStudentRequest("SV001", "An", null, null, "secret1"));
        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            _f.Auth.LoginAsync(new LoginRequest("SV001", "wrong")));
        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            _f.Auth.LoginAsync(new LoginRequest("nobody", "x")));
    }

    [Fact]
    public async Task CreateStudent_DuplicateCodeOrShortPassword_IsRejected()
    {
        await _f.Students.CreateAsync(new CreateStudentRequest("SV001", "An", null, null, "secret1"));
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _f.Students.CreateAsync(new CreateStudentRequest("SV001", "Other", null, null, "secret1")));
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _f.Students.CreateAsync(new CreateStudentRequest("SV002", "B", null, null, "123")));
    }

    [Fact]
    public async Task ListAndGetStudents_Work()
    {
        var created = await _f.Students.CreateAsync(new CreateStudentRequest("SV001", "Nguyen An", null, null, "secret1"));
        await _f.Students.CreateAsync(new CreateStudentRequest("SV002", "Tran Binh", null, null, "secret1"));

        Assert.Equal(2, (await _f.Students.ListAsync(null)).Count);
        Assert.Single(await _f.Students.ListAsync("binh"));
        Assert.Equal("SV001", (await _f.Students.GetAsync(created.Id)).StudentCode);
        Assert.Equal(created.Id, (await _f.Students.GetByCodeAsync(" SV001 ")).Id);
        await Assert.ThrowsAsync<NotFoundException>(() => _f.Students.GetAsync(Guid.NewGuid()));
        await Assert.ThrowsAsync<NotFoundException>(() => _f.Students.GetByCodeAsync("none"));
    }

    [Fact]
    public async Task Seeder_CreatesAccountsPerRole_AndIsIdempotent()
    {
        await DbSeeder.SeedAsync(_f.Db, _f.Hasher, _f.Clock);
        await DbSeeder.SeedAsync(_f.Db, _f.Hasher, _f.Clock);

        Assert.Equal(5, _f.Db.Users.Count());
        Assert.Equal("Admin", (await _f.Auth.LoginAsync(new LoginRequest("admin", DbSeeder.AdminPassword))).Role);
        Assert.Equal("Manager", (await _f.Auth.LoginAsync(new LoginRequest("manager", DbSeeder.ManagerPassword))).Role);
        Assert.Equal("Student", (await _f.Auth.LoginAsync(new LoginRequest("SV001", DbSeeder.StudentPassword))).Role);
    }
}
