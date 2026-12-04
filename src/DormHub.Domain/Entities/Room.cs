using DormHub.Domain.Common;

namespace DormHub.Domain.Entities;

public class Room
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid BuildingId { get; private set; }
    public Building? Building { get; private set; }
    public string Number { get; private set; } = string.Empty;
    public int Capacity { get; private set; }

    /// <summary>Monthly room fee per resident (VND).</summary>
    public decimal MonthlyPrice { get; private set; }
    public RoomStatus Status { get; private set; } = RoomStatus.Available;

    public decimal LastElectricReading { get; private set; }
    public decimal LastWaterReading { get; private set; }

    private Room() { }

    public Room(Guid buildingId, string number, int capacity, decimal monthlyPrice)
    {
        if (string.IsNullOrWhiteSpace(number))
            throw new BusinessRuleException("Room number is required.");
        if (capacity <= 0)
            throw new BusinessRuleException("Room capacity must be greater than zero.");
        if (monthlyPrice < 0)
            throw new BusinessRuleException("Room price cannot be negative.");

        BuildingId = buildingId;
        Number = number.Trim();
        Capacity = capacity;
        MonthlyPrice = monthlyPrice;
    }

    /// <summary>Business rule: a room never exceeds its capacity.</summary>
    public void EnsureCanAccommodate(int currentOccupants)
    {
        if (Status == RoomStatus.Maintenance)
            throw new BusinessRuleException($"Room {Number} is under maintenance.");
        if (currentOccupants >= Capacity)
            throw new BusinessRuleException($"Room {Number} is full ({currentOccupants}/{Capacity}).");
    }

    public void SetStatus(RoomStatus status) => Status = status;

    public void ChangeCapacity(int newCapacity, int currentOccupants)
    {
        if (newCapacity <= 0)
            throw new BusinessRuleException("Room capacity must be greater than zero.");
        if (newCapacity < currentOccupants)
            throw new BusinessRuleException("New capacity is lower than the number of current residents.");
        Capacity = newCapacity;
    }

    public void RecordReadings(decimal electric, decimal water)
    {
        if (electric < LastElectricReading)
            throw new BusinessRuleException("Electric reading cannot be lower than the previous reading.");
        if (water < LastWaterReading)
            throw new BusinessRuleException("Water reading cannot be lower than the previous reading.");
        LastElectricReading = electric;
        LastWaterReading = water;
    }
}
