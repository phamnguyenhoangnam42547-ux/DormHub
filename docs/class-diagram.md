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
        +int Month
        +int Year
        +decimal ElectricKwh
        +decimal WaterM3
        +decimal TotalAmount
        +InvoiceStatus Status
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
        +DateTime ScannedAtUtc
        +bool Granted
        +string Reason
    }
    class BillingCalculator {
        <<static>>
        +ElectricityAmount(decimal) decimal
        +WaterAmount(decimal) decimal
    }

    Building "1" --> "*" Room
    Student "1" --> "*" Contract
    Room "1" --> "*" Contract
    Contract "1" --> "*" Invoice
    Contract "0..1" <-- "*" GateAccessLog
    Student "0..1" <-- "1" AppUser
    Invoice ..> BillingCalculator : giá trị do service tính
```
