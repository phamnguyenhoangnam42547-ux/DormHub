using DormHub.Domain;

namespace DormHub.Application.Dtos;

// ---- Auth ----
public record LoginRequest(string Username, string Password);
public record LoginResponse(string AccessToken, DateTime ExpiresAtUtc, string Role, Guid? StudentId);

// ---- Students ----
public record CreateStudentRequest(string StudentCode, string FullName, string? Email, string? Phone, string Password);
public record StudentDto(Guid Id, string StudentCode, string FullName, string? Email, string? Phone);

// ---- Buildings and rooms ----
public record CreateBuildingRequest(string Name, string? Address);
public record BuildingDto(Guid Id, string Name, string? Address);
public record CreateRoomRequest(Guid BuildingId, string Number, int Capacity, decimal MonthlyPrice);
public record UpdateRoomRequest(int? Capacity, RoomStatus? Status);
public record RoomDto(Guid Id, string Building, string Number, int Capacity, int Occupied, decimal MonthlyPrice, RoomStatus Status);

// ---- Contracts ----
public record CreateContractRequest(Guid StudentId, Guid RoomId, DateOnly StartDate, DateOnly EndDate);
public record RenewContractRequest(DateOnly NewEndDate);
public record ContractDto(Guid Id, Guid StudentId, string StudentCode, string StudentName,
    Guid RoomId, string Building, string RoomNumber, DateOnly StartDate, DateOnly EndDate,
    ContractStatus Status, DateOnly? TerminatedOn);
public record QrTokenDto(string Token, DateTime ExpiresAtUtc);

// ---- Invoices ----
public record GenerateInvoicesRequest(Guid RoomId, int Month, int Year, decimal ElectricReading, decimal WaterReading);
public record InvoiceDto(Guid Id, Guid ContractId, string StudentCode, string StudentName, string Building,
    string RoomNumber, int Month, int Year, decimal ElectricKwh, decimal WaterM3,
    decimal ElectricAmount, decimal WaterAmount, decimal RoomFee, decimal TotalAmount,
    InvoiceStatus Status, DateOnly DueDate, DateTime? PaidAtUtc);

// ---- Gate ----
public record GateScanRequest(string Token);
public record GateScanResult(bool Granted, string Reason, string? StudentCode, string? StudentName, string? Room);
