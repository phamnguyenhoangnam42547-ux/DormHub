using DormHub.Application.Dtos;
using DormHub.Domain;
using DormHub.Domain.Common;
using DormHub.Domain.Entities;
using DormHub.Domain.Services;
using DormHub.Infrastructure.Security;
using Xunit;

namespace DormHub.Tests;

public class BillingAndGateTests
{
    private readonly TestFixture _f = new();

    [Theory]
    [InlineData(0, 0)]
    [InlineData(25, 50_000)]
    [InlineData(50, 100_000)]
    [InlineData(51, 102_500)]
    [InlineData(100, 225_000)]
    [InlineData(101, 228_000)]
    [InlineData(150, 375_000)]
    public void ElectricityAmount_TierBoundaries_CalculatesCorrectly(decimal kwh, decimal expected)
    {
        Assert.Equal(expected, BillingCalculator.ElectricityAmount(kwh));
    }

    [Fact]
    public void Invoice_Create_NegativeAmount_Throws()
    {
        Assert.Throws<BusinessRuleException>(() =>
            Invoice.Create(Guid.NewGuid(), 11, 2026, 10, 2, -1m, 10_000m, 300_000m, new DateOnly(2026, 12, 1)));
    }

    [Fact]
    public async Task GenerateInvoices_ThreeResidentsAndOneTerminated_SplitsOnlyActiveResidents()
    {
        var room = await _f.AddRoomAsync(4, 300_000m, "B201");
        var s1 = await _f.AddStudentAsync("SV101");
        var s2 = await _f.AddStudentAsync("SV102");
        var s3 = await _f.AddStudentAsync("SV103");
        var s4 = await _f.AddStudentAsync("SV104");

        await _f.AssignAsync(s1.Id, room.Id);
        await _f.AssignAsync(s2.Id, room.Id);
        await _f.AssignAsync(s3.Id, room.Id);
        var terminated = await _f.AssignAsync(s4.Id, room.Id);
        await _f.Contracts.TerminateAsync(terminated.Id);

        // 150 kWh = 375,000 VND; 6 m3 = 60,000 VND -> divided by 3 active residents
        var invoices = await _f.Invoices.GenerateForRoomAsync(
            new GenerateInvoicesRequest(room.Id, _f.Today.Month, _f.Today.Year, 150, 6));

        Assert.Equal(3, invoices.Count);
        Assert.All(invoices, inv =>
        {
            Assert.Equal(50m, inv.ElectricKwh);
            Assert.Equal(2m, inv.WaterM3);
            Assert.Equal(125_000m, inv.ElectricAmount);
            Assert.Equal(20_000m, inv.WaterAmount);
            Assert.Equal(300_000m, inv.RoomFee);
            Assert.Equal(445_000m, inv.TotalAmount);
        });
    }

    [Fact]
    public async Task GateScan_ValidExpiredTerminatedAndBadSignature_RecordsExpectedOutcomes()
    {
        var room = await _f.AddRoomAsync(2, number: "C101");
        var student = await _f.AddStudentAsync("SV201");
        var contract = await _f.AssignAsync(student.Id, room.Id, 2);
        var token = (await _f.Contracts.GetQrTokenAsync(contract.Id, student.Id)).Token;

        // 1. Valid QR scan
        var validScan = await _f.Gate.ScanAsync(new GateScanRequest(token));
        Assert.True(validScan.Granted);
        Assert.Equal("SV201", validScan.StudentCode);

        // 2. Tampered signature
        var parts = token.Split('.');
        var invalidSigToken = parts[0] + "." + new string(parts[1].Reverse().ToArray());
        var badSigScan = await _f.Gate.ScanAsync(new GateScanRequest(invalidSigToken));
        Assert.False(badSigScan.Granted);
        Assert.Contains("signature", badSigScan.Reason);

        // 3. Terminated contract
        await _f.Contracts.TerminateAsync(contract.Id);
        var terminatedScan = await _f.Gate.ScanAsync(new GateScanRequest(token));
        Assert.False(terminatedScan.Granted);
        Assert.Contains("not in effect", terminatedScan.Reason);

        // 4. Expired QR token
        _f.Clock.UtcNow = _f.Clock.UtcNow.AddMonths(3);
        var expiredScan = await _f.Gate.ScanAsync(new GateScanRequest(token));
        Assert.False(expiredScan.Granted);
        Assert.Contains("expired", expiredScan.Reason);

        var logs = await _f.Gate.RecentLogsAsync(10);
        Assert.Equal(4, logs.Count);
        Assert.Equal(1, logs.Count(l => l.Granted));
        Assert.Equal(3, logs.Count(l => !l.Granted));
    }

    [Fact]
    public void QrCoderImageRenderer_RenderPng_ReturnsValidPngHeader()
    {
        var renderer = new QrCoderImageRenderer();
        var bytes = renderer.RenderPng("dormhub-sample-qr-token");

        Assert.True(bytes.Length > 8);
        Assert.Equal(0x89, bytes[0]);
        Assert.Equal((byte)'P', bytes[1]);
        Assert.Equal((byte)'N', bytes[2]);
        Assert.Equal((byte)'G', bytes[3]);
    }
}
