using Xunit;
using DormHub.Domain;
using DormHub.Domain.Common;
using DormHub.Domain.Entities;
using DormHub.Domain.Services;

namespace DormHub.Tests;

public class RoomTests
{
    private static Room NewRoom(int capacity = 2) => new(Guid.NewGuid(), "A101", capacity, 300_000m);

    [Fact]
    public void EnsureCanAccommodate_RoomWithVacancy_DoesNotThrow() =>
        NewRoom(2).EnsureCanAccommodate(1);

    [Fact]
    public void EnsureCanAccommodate_FullRoom_Throws()
    {
        var ex = Assert.Throws<BusinessRuleException>(() => NewRoom(2).EnsureCanAccommodate(2));
        Assert.Contains("full", ex.Message);
    }

    [Fact]
    public void EnsureCanAccommodate_RoomUnderMaintenance_Throws()
    {
        var room = NewRoom();
        room.SetStatus(RoomStatus.Maintenance);
        Assert.Throws<BusinessRuleException>(() => room.EnsureCanAccommodate(0));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Constructor_NonPositiveCapacity_Throws(int capacity) =>
        Assert.Throws<BusinessRuleException>(() => new Room(Guid.NewGuid(), "A1", capacity, 1m));

    [Fact]
    public void Constructor_BlankNumberOrNegativePrice_Throws()
    {
        Assert.Throws<BusinessRuleException>(() => new Room(Guid.NewGuid(), " ", 2, 1m));
        Assert.Throws<BusinessRuleException>(() => new Room(Guid.NewGuid(), "A1", 2, -1m));
    }

    [Fact]
    public void ChangeCapacity_BelowOccupants_Throws()
    {
        var room = NewRoom(4);
        Assert.Throws<BusinessRuleException>(() => room.ChangeCapacity(2, 3));
        Assert.Throws<BusinessRuleException>(() => room.ChangeCapacity(0, 0));
        room.ChangeCapacity(3, 3);
        Assert.Equal(3, room.Capacity);
    }

    [Fact]
    public void RecordReadings_LowerThanPrevious_Throws()
    {
        var room = NewRoom();
        room.RecordReadings(100, 20);
        Assert.Throws<BusinessRuleException>(() => room.RecordReadings(90, 25));
        Assert.Throws<BusinessRuleException>(() => room.RecordReadings(110, 10));
        room.RecordReadings(120, 30);
        Assert.Equal(120, room.LastElectricReading);
    }
}

public class ContractTests
{
    private static readonly DateOnly Today = new(2026, 11, 14);

    private static Contract NewContract(int months = 6) =>
        Contract.Create(Guid.NewGuid(), Guid.NewGuid(), Today, Today.AddMonths(months), Today);

    [Fact]
    public void Create_ValidDates_IsActive()
    {
        var c = NewContract();
        Assert.Equal(ContractStatus.Active, c.Status);
        Assert.True(c.IsInEffectOn(Today));
        Assert.False(c.IsInEffectOn(Today.AddDays(-1)));
        Assert.False(c.IsInEffectOn(Today.AddMonths(7)));
    }

    [Fact]
    public void Create_InvalidDates_Throws()
    {
        var g = Guid.NewGuid();
        Assert.Throws<BusinessRuleException>(() => Contract.Create(g, g, Today, Today, Today));
        Assert.Throws<BusinessRuleException>(() => Contract.Create(g, g, Today, Today.AddDays(10), Today));
        Assert.Throws<BusinessRuleException>(() => Contract.Create(g, g, Today.AddMonths(-6), Today.AddMonths(-3), Today));
    }

    [Fact]
    public void Terminate_ActiveContract_ChangesStatus_AndSecondTerminateThrows()
    {
        var c = NewContract();
        c.Terminate(Today);
        Assert.Equal(ContractStatus.Terminated, c.Status);
        Assert.Equal(Today, c.TerminatedOn);
        Assert.False(c.IsInEffectOn(Today));
        Assert.Throws<BusinessRuleException>(() => c.Terminate(Today));
    }

    [Fact]
    public void Renew_ExtendsEndDate_ButNotBackwards()
    {
        var c = NewContract();
        var newEnd = c.EndDate.AddMonths(3);
        c.Renew(newEnd);
        Assert.Equal(newEnd, c.EndDate);
        Assert.Throws<BusinessRuleException>(() => c.Renew(newEnd));
    }

    [Fact]
    public void Renew_TerminatedContract_Throws()
    {
        var c = NewContract();
        c.Terminate(Today);
        Assert.Throws<BusinessRuleException>(() => c.Renew(Today.AddYears(1)));
    }

    [Fact]
    public void MarkExpired_OnlyAffectsActive()
    {
        var c = NewContract();
        c.MarkExpired();
        Assert.Equal(ContractStatus.Expired, c.Status);

        var t = NewContract();
        t.Terminate(Today);
        t.MarkExpired();
        Assert.Equal(ContractStatus.Terminated, t.Status);
    }

    [Fact]
    public void QrExpiresAtUtc_IsEndOfLastContractDayInVietnamTime()
    {
        var c = NewContract();
        var expected = new DateTime(c.EndDate.Year, c.EndDate.Month, c.EndDate.Day, 16, 59, 59, DateTimeKind.Utc);
        Assert.Equal(expected, c.QrExpiresAtUtc().AddTicks(-(c.QrExpiresAtUtc().Ticks % TimeSpan.TicksPerSecond)));
    }
}

public class InvoiceAndBillingTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(50, 100_000)]
    [InlineData(100, 225_000)]
    [InlineData(120, 285_000)]
    public void ElectricityAmount_AppliesProgressiveTiers(decimal kwh, decimal expected) =>
        Assert.Equal(expected, BillingCalculator.ElectricityAmount(kwh));

    [Fact]
    public void WaterAmount_IsFlatRate() =>
        Assert.Equal(35_000m, BillingCalculator.WaterAmount(3.5m));

    [Fact]
    public void Billing_NegativeConsumption_Throws()
    {
        Assert.Throws<BusinessRuleException>(() => BillingCalculator.ElectricityAmount(-1));
        Assert.Throws<BusinessRuleException>(() => BillingCalculator.WaterAmount(-1));
    }

    [Fact]
    public void Invoice_Create_SumsComponents_AndPayTwiceThrows()
    {
        var inv = Invoice.Create(Guid.NewGuid(), 11, 2026, 10, 2, 20_000, 20_000, 300_000, new DateOnly(2026, 12, 1));
        Assert.Equal(340_000m, inv.TotalAmount);
        Assert.Equal(InvoiceStatus.Unpaid, inv.Status);

        inv.MarkPaid(DateTime.UtcNow);
        Assert.Equal(InvoiceStatus.Paid, inv.Status);
        Assert.NotNull(inv.PaidAtUtc);
        Assert.Throws<BusinessRuleException>(() => inv.MarkPaid(DateTime.UtcNow));
    }

    [Fact]
    public void Invoice_Create_InvalidMonthOrNegativeUsage_Throws()
    {
        Assert.Throws<BusinessRuleException>(() =>
            Invoice.Create(Guid.NewGuid(), 13, 2026, 1, 1, 0, 0, 0, new DateOnly(2026, 12, 1)));
        Assert.Throws<BusinessRuleException>(() =>
            Invoice.Create(Guid.NewGuid(), 1, 2026, -1, 1, 0, 0, 0, new DateOnly(2026, 12, 1)));
    }
}

public class EntityValidationTests
{
    [Fact]
    public void Student_RequiresCodeAndName()
    {
        Assert.Throws<BusinessRuleException>(() => new Student(" ", "A", null, null));
        Assert.Throws<BusinessRuleException>(() => new Student("SV1", " ", null, null));
    }

    [Fact]
    public void Building_RequiresName() =>
        Assert.Throws<BusinessRuleException>(() => new Building(" ", null));

    [Fact]
    public void AppUser_StudentRoleNeedsStudentId()
    {
        Assert.Throws<BusinessRuleException>(() => new AppUser("sv1", "hash", UserRole.Student));
        Assert.Throws<BusinessRuleException>(() => new AppUser(" ", "hash", UserRole.Admin));
        var ok = new AppUser("admin", "hash", UserRole.Admin);
        Assert.Null(ok.StudentId);
    }
}
