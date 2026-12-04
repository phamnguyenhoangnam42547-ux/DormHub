namespace DormHub.Domain;

public enum UserRole
{
    Admin = 1,
    Manager = 2,
    Student = 3
}

public enum RoomStatus
{
    Available = 1,
    Maintenance = 2
}

public enum ContractStatus
{
    Active = 1,
    Expired = 2,
    Terminated = 3
}

public enum InvoiceStatus
{
    Unpaid = 1,
    Paid = 2
}
