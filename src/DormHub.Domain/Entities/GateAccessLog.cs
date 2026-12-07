namespace DormHub.Domain.Entities;

/// <summary>Audit entry recorded for every QR scan attempt at the dormitory gate.</summary>
public class GateAccessLog
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid? ContractId { get; private set; }
    public DateTime ScannedAtUtc { get; private set; }
    public bool Granted { get; private set; }
    public string Reason { get; private set; } = string.Empty;

    private GateAccessLog() { }

    public GateAccessLog(Guid? contractId, DateTime scannedAtUtc, bool granted, string reason)
    {
        ContractId = contractId;
        ScannedAtUtc = scannedAtUtc;
        Granted = granted;
        Reason = reason ?? string.Empty;
    }
}
