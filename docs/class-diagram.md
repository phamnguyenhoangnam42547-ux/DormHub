# Sơ đồ lớp tầng Domain

```mermaid
classDiagram
    class Building {
        +Guid Id
        +string Name
        +string? Address
    }
    class Room {
        +Guid Id
        +string Number
        +int Capacity
        +decimal MonthlyPrice
        +RoomStatus Status
        +decimal LastElectricReading
        +decimal LastWaterReading
        +EnsureCanAccommodate(int occupants)
        +SetStatus(RoomStatus)
        +ChangeCapacity(int, int)
        +RecordReadings(decimal, decimal)
    }
    class Student {
        +Guid Id
        +string StudentCode
        +string FullName
        +string? Email
        +string? Phone
    }
    class Contract {
        +Guid Id
        +DateOnly StartDate
        +DateOnly EndDate
        +ContractStatus Status
        +Create(...)$ Contract
        +IsInEffectOn(DateOnly) bool
        +Terminate(DateOnly)
        +Renew(DateOnly)
        +MarkExpired()
        +QrExpiresAtUtc() DateTime
    }
    class Invoice {
        +Guid Id
        +Guid ContractId
        +int Month
        +int Year
        +decimal ElectricKwh
        +decimal WaterM3
        +decimal ElectricAmount
        +decimal WaterAmount
        +decimal RoomFee
        +decimal TotalAmount
        +InvoiceStatus Status
        +DateOnly DueDate
        +DateTime? PaidAtUtc
        +Create(...)$ Invoice
        +MarkPaid(DateTime)
    }
    class AppUser {
        +string Username
        +string PasswordHash
        +UserRole Role
        +Guid? StudentId
    }
    class GateAccessLog {
        +Guid Id
        +Guid? ContractId
        +DateTime ScannedAtUtc
        +bool Granted
        +string Reason
    }
    class BillingCalculator {
        <<static>>
        +decimal WaterPricePerM3
        +ElectricityAmount(decimal) decimal
        +WaterAmount(decimal) decimal
    }

    Building "1" --> "*" Room
    Student "1" --> "*" Contract
    Room "1" --> "*" Contract
    Contract "1" --> "*" Invoice
    Contract "0..1" <-- "*" GateAccessLog
    Student "0..1" <-- "1" AppUser
    Invoice ..> BillingCalculator : giá trị do InvoiceService tính
```

## Thành phần Hóa đơn & Cổng QR

```mermaid
classDiagram
    class InvoicesController {
        +Generate(GenerateInvoicesRequest) List~InvoiceDto~
        +List(int?, int?, InvoiceStatus?) List~InvoiceDto~
        +Get(Guid) InvoiceDto
        +Pay(Guid) InvoiceDto
        +Mine() List~InvoiceDto~
    }
    class InvoiceService {
        +GenerateForRoomAsync(GenerateInvoicesRequest) List~InvoiceDto~
        +ListAsync(int?, int?, InvoiceStatus?, Guid?) List~InvoiceDto~
        +GetAsync(Guid, Guid?) InvoiceDto
        +PayAsync(Guid) InvoiceDto
    }
    class GateController {
        +Scan(GateScanRequest) GateScanResult
        +Logs(int) List~GateAccessLog~
    }
    class GateService {
        +ScanAsync(GateScanRequest) GateScanResult
        +RecentLogsAsync(int) List~GateAccessLog~
    }
    class QrCoderImageRenderer {
        +RenderPng(string) byte[]
    }

    InvoicesController --> InvoiceService
    GateController --> GateService
```
