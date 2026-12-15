# ParkSmart-MVC — UML Diagrams and ERD

> All diagrams are written in **Mermaid**. They render automatically on GitHub and in VS Code (with a Mermaid preview extension).
> To export an image for the booklet or presentation: paste a diagram into **mermaid.live** and download PNG or SVG.

**Contents**

1. [Use Case Diagram](#1-use-case-diagram)
2. [Class Diagram (Domain)](#2-class-diagram-domain)
3. [Class Diagram (Services and Real-Time)](#3-class-diagram-services-and-real-time)
4. [ERD (Database)](#4-erd-database)
5. [Sequence Diagram: Reserve a Spot](#5-sequence-diagram-reserve-a-spot)
6. [Sequence Diagram: Automatic Expiry](#6-sequence-diagram-automatic-expiry)
7. [Sequence Diagram: Check-in and Check-out](#7-sequence-diagram-check-in-and-check-out)
8. [State Diagrams](#8-state-diagrams)
9. [System Architecture](#9-system-architecture)

---

## 1. Use Case Diagram

```mermaid
flowchart LR
    Guest(["Guest"])
    Driver(["Driver"])
    Attendant(["Attendant"])
    Admin(["Admin"])
    Timer(["System Timer"])

    subgraph SYS["ParkSmart-MVC"]
        UC01(["Register / Login"])
        UC02(["Manage vehicles"])
        UC03(["View live garage map"])
        UC04(["View central display board"])
        UC05(["Reserve a spot"])
        UC06(["View / cancel reservations"])
        UC07(["Expire reservations automatically"])
        UC08(["Check in a vehicle"])
        UC09(["Check out and issue invoice"])
        UC10(["View invoices"])
        UC11(["Manage garage layout"])
        UC12(["Manage pricing rules"])
        UC13(["View reports"])
        UC14(["Manage staff accounts"])
    end

    Guest --- UC01
    Guest --- UC04

    Driver --- UC01
    Driver --- UC02
    Driver --- UC03
    Driver --- UC04
    Driver --- UC05
    Driver --- UC06
    Driver --- UC10

    Attendant --- UC08
    Attendant --- UC09
    Attendant --- UC04

    Admin --- UC11
    Admin --- UC12
    Admin --- UC13
    Admin --- UC14
    Admin --- UC04

    Timer --- UC07
```

---

## 2. Class Diagram (Domain)

```mermaid
classDiagram
    direction LR

    class ApplicationUser {
        +string Id
        +string FullName
        +string Email
        +string PhoneNumber
    }

    class Garage {
        +int Id
        +string Name
        +string Address
        +string City
        +bool IsActive
    }

    class Floor {
        +int Id
        +int GarageId
        +int FloorNumber
        +string Name
    }

    class Section {
        +int Id
        +int FloorId
        +string Name
    }

    class ParkingSlot {
        +int Id
        +int SectionId
        +string SlotNumber
        +SlotType SlotType
        +SlotStatus Status
        +byte[] RowVersion
    }

    class PricingRule {
        +int Id
        +int GarageId
        +SlotType SlotType
        +decimal HourlyRate
        +int GraceMinutes
        +decimal PenaltyPerHour
    }

    class Vehicle {
        +int Id
        +string UserId
        +string PlateNumber
        +string Model
        +string Color
    }

    class Reservation {
        +int Id
        +string UserId
        +int SlotId
        +int VehicleId
        +DateTime ReservedAt
        +DateTime ExpiresAt
        +ReservationStatus Status
    }

    class ParkingSession {
        +int Id
        +int ReservationId
        +DateTime EntryTime
        +DateTime? ExitTime
    }

    class Invoice {
        +int Id
        +int SessionId
        +int BilledHours
        +decimal Amount
        +decimal Penalty
        +decimal Total
        +PaymentMethod PaymentMethod
        +DateTime? PaidAt
    }

    class SlotType {
        <<enumeration>>
        Regular
        Disabled
        Electric
        VIP
    }

    class SlotStatus {
        <<enumeration>>
        Available
        Reserved
        Occupied
        OutOfService
    }

    class ReservationStatus {
        <<enumeration>>
        Active
        CheckedIn
        Completed
        Cancelled
        Expired
    }

    class PaymentMethod {
        <<enumeration>>
        Cash
        Card
        Online
    }

    Garage "1" --> "*" Floor : has
    Floor "1" --> "*" Section : has
    Section "1" --> "*" ParkingSlot : has
    Garage "1" --> "*" PricingRule : defines
    ApplicationUser "1" --> "*" Vehicle : owns
    ApplicationUser "1" --> "*" Reservation : makes
    ParkingSlot "1" --> "*" Reservation : reserved in
    Vehicle "1" --> "*" Reservation : used for
    Reservation "1" --> "0..1" ParkingSession : becomes
    ParkingSession "1" --> "0..1" Invoice : billed by
    ParkingSlot ..> SlotType
    ParkingSlot ..> SlotStatus
    Reservation ..> ReservationStatus
    Invoice ..> PaymentMethod
```

---

## 3. Class Diagram (Services and Real-Time)

```mermaid
classDiagram
    direction TB

    class ReservationController
    class SessionController
    class DashboardController

    class IReservationService {
        <<interface>>
        +ReserveAsync(userId, slotId, vehicleId) Reservation
        +CancelAsync(reservationId, userId)
        +GetUserReservationsAsync(userId)
    }

    class ISlotService {
        <<interface>>
        +ChangeStatusAsync(slotId, status)
        +GetGarageSlotsAsync(garageId)
    }

    class IPricingService {
        <<interface>>
        +CalculateAsync(session, slot, garageId) decimal
    }

    class ISessionService {
        <<interface>>
        +CheckInAsync(reservationId)
        +CheckOutAsync(sessionId, paymentMethod) Invoice
    }

    class ParkingHub {
        <<SignalR Hub>>
        +JoinGarage(garageId)
        +LeaveGarage(garageId)
    }

    class ReservationExpiryService {
        <<BackgroundService>>
        +ExecuteAsync()
    }

    class ApplicationDbContext {
        +DbSet Garages
        +DbSet ParkingSlots
        +DbSet Reservations
        +DbSet ParkingSessions
        +DbSet Invoices
    }

    ReservationController --> IReservationService
    SessionController --> ISessionService
    DashboardController --> ISlotService

    IReservationService ..> ISlotService : changes status
    ISessionService ..> ISlotService : changes status
    ISessionService ..> IPricingService : calculates fee
    ReservationExpiryService ..> ISlotService : frees slots

    ISlotService ..> ParkingHub : broadcasts
    IReservationService ..> ApplicationDbContext
    ISessionService ..> ApplicationDbContext
    ISlotService ..> ApplicationDbContext
    IPricingService ..> ApplicationDbContext
```

---

## 4. ERD (Database)

```mermaid
erDiagram
    ASPNETUSERS ||--o{ VEHICLES : owns
    ASPNETUSERS ||--o{ RESERVATIONS : makes
    GARAGES ||--o{ FLOORS : has
    GARAGES ||--o{ PRICING_RULES : defines
    FLOORS ||--o{ SECTIONS : has
    SECTIONS ||--o{ PARKING_SLOTS : has
    PARKING_SLOTS ||--o{ RESERVATIONS : "reserved in"
    VEHICLES ||--o{ RESERVATIONS : "used for"
    RESERVATIONS ||--o| PARKING_SESSIONS : becomes
    PARKING_SESSIONS ||--o| INVOICES : "billed by"

    ASPNETUSERS {
        string Id PK
        string FullName
        string Email
        string PhoneNumber
        string PasswordHash
    }

    GARAGES {
        int Id PK
        string Name
        string Address
        string City
        bool IsActive
    }

    FLOORS {
        int Id PK
        int GarageId FK
        int FloorNumber
        string Name
    }

    SECTIONS {
        int Id PK
        int FloorId FK
        string Name
    }

    PARKING_SLOTS {
        int Id PK
        int SectionId FK
        string SlotNumber
        int SlotType
        int Status
        binary RowVersion
    }

    PRICING_RULES {
        int Id PK
        int GarageId FK
        int SlotType
        decimal HourlyRate
        int GraceMinutes
        decimal PenaltyPerHour
    }

    VEHICLES {
        int Id PK
        string UserId FK
        string PlateNumber
        string Model
        string Color
    }

    RESERVATIONS {
        int Id PK
        string UserId FK
        int SlotId FK
        int VehicleId FK
        datetime ReservedAt
        datetime ExpiresAt
        int Status
    }

    PARKING_SESSIONS {
        int Id PK
        int ReservationId FK
        datetime EntryTime
        datetime ExitTime
    }

    INVOICES {
        int Id PK
        int SessionId FK
        int BilledHours
        decimal Amount
        decimal Penalty
        decimal Total
        int PaymentMethod
        datetime PaidAt
    }
```

**Notes**
- `ASPNETUSERS` is the ASP.NET Core Identity users table (extended with `FullName`).
- Unique index on `(SectionId, SlotNumber)` in `PARKING_SLOTS`.
- Index on `(Status, ExpiresAt)` in `RESERVATIONS` for the expiry scan.
- `RowVersion` is the concurrency token that prevents double booking.

---

## 5. Sequence Diagram: Reserve a Spot

```mermaid
sequenceDiagram
    autonumber
    actor Driver
    participant UI as Browser
    participant RC as ReservationController
    participant RS as ReservationService
    participant DB as SQL Server
    participant SS as SlotService
    participant Hub as ParkingHub
    participant Others as Other Clients

    Driver->>UI: Select spot and vehicle, press Reserve
    UI->>RC: POST /Reservation/Create
    RC->>RS: ReserveAsync(userId, slotId, vehicleId)
    RS->>DB: Begin transaction, load slot
    DB-->>RS: Slot (status, RowVersion)

    alt Slot is not Available
        RS-->>RC: Error: spot unavailable
        RC-->>UI: Show "This spot was just taken"
    else Slot is Available
        RS->>DB: Set slot Reserved, create Reservation (ExpiresAt = now + 15 min)
        alt Concurrency conflict (RowVersion changed)
            DB-->>RS: DbUpdateConcurrencyException
            RS-->>RC: Error: spot taken by someone else
            RC-->>UI: Show "This spot was just taken"
        else Saved successfully
            DB-->>RS: Commit
            RS->>SS: Broadcast status change
            SS->>Hub: SlotStatusChanged(slotId, Reserved)
            Hub-->>Others: Update spot to Reserved (live)
            RS-->>RC: Reservation
            RC-->>UI: Confirmation page with countdown
        end
    end
```

---

## 6. Sequence Diagram: Automatic Expiry

```mermaid
sequenceDiagram
    autonumber
    participant Timer as ReservationExpiryService
    participant DB as SQL Server
    participant SS as SlotService
    participant Hub as ParkingHub
    participant Clients as All Clients

    loop Every 30 seconds
        Timer->>DB: Find Active reservations where ExpiresAt <= now
        DB-->>Timer: List of expired reservations

        loop For each expired reservation
            Timer->>DB: Set reservation status to Expired
            Timer->>SS: ChangeStatusAsync(slotId, Available)
            SS->>DB: Save slot as Available
            SS->>Hub: SlotStatusChanged(slotId, Available)
            Hub-->>Clients: Update spot to Available (live)
        end
    end
```

---

## 7. Sequence Diagram: Check-in and Check-out

```mermaid
sequenceDiagram
    autonumber
    actor Attendant
    participant UI as Browser
    participant SC as SessionController
    participant Svc as SessionService
    participant PS as PricingService
    participant DB as SQL Server
    participant SS as SlotService
    participant Hub as ParkingHub

    Note over Attendant,Hub: Check-in
    Attendant->>UI: Search by plate or reservation number
    UI->>SC: GET /Session/CheckIn?query=...
    SC-->>UI: Reservation details
    Attendant->>UI: Press Check in
    UI->>SC: POST /Session/CheckIn
    SC->>Svc: CheckInAsync(reservationId)

    alt Reservation expired or not Active
        Svc-->>SC: Error
        SC-->>UI: Show rejection message
    else Valid reservation
        Svc->>DB: Create session (EntryTime), reservation = CheckedIn
        Svc->>SS: ChangeStatusAsync(slotId, Occupied)
        SS->>Hub: SlotStatusChanged(slotId, Occupied)
        SC-->>UI: Check-in confirmed
    end

    Note over Attendant,Hub: Check-out
    Attendant->>UI: Press Check out
    UI->>SC: POST /Session/CheckOut
    SC->>Svc: CheckOutAsync(sessionId, paymentMethod)
    Svc->>DB: Set ExitTime
    Svc->>PS: CalculateAsync(session, slot, garageId)
    PS->>DB: Load pricing rule
    PS-->>Svc: Total fee
    Svc->>DB: Create invoice, reservation = Completed
    Svc->>SS: ChangeStatusAsync(slotId, Available)
    SS->>Hub: SlotStatusChanged(slotId, Available)
    SC-->>UI: Invoice summary
```

---

## 8. State Diagrams

### 8.1 Parking Spot Status

```mermaid
stateDiagram-v2
    [*] --> Available
    Available --> Reserved : Driver reserves
    Reserved --> Occupied : Attendant checks in
    Reserved --> Available : Cancel or expire
    Occupied --> Available : Attendant checks out
    Available --> OutOfService : Admin
    OutOfService --> Available : Admin
```

### 8.2 Reservation Status

```mermaid
stateDiagram-v2
    [*] --> Active : Driver confirms
    Active --> CheckedIn : Attendant checks in
    Active --> Cancelled : Driver cancels
    Active --> Expired : Hold time runs out
    CheckedIn --> Completed : Check-out and invoice
    Completed --> [*]
    Cancelled --> [*]
    Expired --> [*]
```

---

## 9. System Architecture

```mermaid
flowchart TB
    subgraph Clients["Clients (Browser)"]
        D["Driver"]
        A["Attendant"]
        AD["Admin"]
        B["Display Board"]
    end

    subgraph App["ASP.NET Core MVC Application"]
        C["Controllers and Views"]
        S["Services: Reservation, Slot, Session, Pricing"]
        H["SignalR Hub: ParkingHub"]
        BG["Background Service: Reservation Expiry"]
        ID["ASP.NET Core Identity"]
    end

    DB[("SQL Server")]

    D --> C
    A --> C
    AD --> C
    B <-->|WebSocket| H
    D <-->|WebSocket| H

    C --> ID
    C --> S
    S --> H
    BG --> S
    S --> DB
    ID --> DB
```
