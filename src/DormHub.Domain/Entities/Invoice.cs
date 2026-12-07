using DormHub.Domain.Common;

namespace DormHub.Domain.Entities;

public class Invoice
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ContractId { get; private set; }
    public Contract? Contract { get; private set; }
    public int Month { get; private set; }
    public int Year { get; private set; }
    public decimal ElectricKwh { get; private set; }
    public decimal WaterM3 { get; private set; }
    public decimal ElectricAmount { get; private set; }
    public decimal WaterAmount { get; private set; }
    public decimal RoomFee { get; private set; }
    public decimal TotalAmount { get; private set; }
    public InvoiceStatus Status { get; private set; } = InvoiceStatus.Unpaid;
    public DateOnly DueDate { get; private set; }
    public DateTime? PaidAtUtc { get; private set; }

    private Invoice() { }

    /// <summary>Creates a monthly invoice for a resident contract with validated consumption and fee amounts.</summary>
    public static Invoice Create(Guid contractId, int month, int year, decimal kwhShare, decimal m3Share,
        decimal electricAmount, decimal waterAmount, decimal roomFee, DateOnly dueDate)
    {
        if (month is < 1 or > 12)
            throw new BusinessRuleException("Month must be between 1 and 12.");
        if (kwhShare < 0 || m3Share < 0)
            throw new BusinessRuleException("Consumption cannot be negative.");
        if (electricAmount < 0 || waterAmount < 0 || roomFee < 0)
            throw new BusinessRuleException("Invoice amounts cannot be negative.");

        return new Invoice
        {
            ContractId = contractId,
            Month = month,
            Year = year,
            ElectricKwh = kwhShare,
            WaterM3 = m3Share,
            ElectricAmount = electricAmount,
            WaterAmount = waterAmount,
            RoomFee = roomFee,
            TotalAmount = electricAmount + waterAmount + roomFee,
            DueDate = dueDate
        };
    }

    /// <summary>Marks an unpaid invoice as paid at the given UTC timestamp.</summary>
    public void MarkPaid(DateTime utcNow)
    {
        if (Status == InvoiceStatus.Paid)
            throw new BusinessRuleException("Invoice is already paid.");
        Status = InvoiceStatus.Paid;
        PaidAtUtc = utcNow;
    }
}
