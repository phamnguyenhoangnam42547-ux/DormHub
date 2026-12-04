using DormHub.Domain.Common;

namespace DormHub.Domain.Entities;

public class Contract
{
    public const int MinimumDurationDays = 30;
    private const int VietnamUtcOffsetHours = 7;

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid StudentId { get; private set; }
    public Student? Student { get; private set; }
    public Guid RoomId { get; private set; }
    public Room? Room { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public ContractStatus Status { get; private set; } = ContractStatus.Active;
    public DateOnly? TerminatedOn { get; private set; }

    private Contract() { }

    public static Contract Create(Guid studentId, Guid roomId, DateOnly start, DateOnly end, DateOnly today)
    {
        if (end <= start)
            throw new BusinessRuleException("Contract end date must be after the start date.");
        if (end.DayNumber - start.DayNumber < MinimumDurationDays)
            throw new BusinessRuleException($"Contract must last at least {MinimumDurationDays} days.");
        if (end < today)
            throw new BusinessRuleException("Contract end date is already in the past.");

        return new Contract
        {
            StudentId = studentId,
            RoomId = roomId,
            StartDate = start,
            EndDate = end
        };
    }

    public bool IsInEffectOn(DateOnly date) =>
        Status == ContractStatus.Active && date >= StartDate && date <= EndDate;

    public void Terminate(DateOnly today)
    {
        if (Status != ContractStatus.Active)
            throw new BusinessRuleException("Only an active contract can be terminated.");
        Status = ContractStatus.Terminated;
        TerminatedOn = today;
    }

    public void Renew(DateOnly newEndDate)
    {
        if (Status != ContractStatus.Active)
            throw new BusinessRuleException("Only an active contract can be renewed.");
        if (newEndDate <= EndDate)
            throw new BusinessRuleException("New end date must be later than the current end date.");
        EndDate = newEndDate;
    }

    public void MarkExpired()
    {
        if (Status == ContractStatus.Active)
            Status = ContractStatus.Expired;
    }

    /// <summary>The gate QR code of this contract stops working at the end of the last contract day (Vietnam time).</summary>
    public DateTime QrExpiresAtUtc() =>
        DateTime.SpecifyKind(EndDate.ToDateTime(TimeOnly.MaxValue).AddHours(-VietnamUtcOffsetHours), DateTimeKind.Utc);
}
