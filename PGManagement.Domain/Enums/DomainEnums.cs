namespace PGManagement.Domain.Enums;

public enum UserRole
{
    Owner = 1,
    Staff = 2,
    SuperAdmin = 3
}

public enum PropertyType
{
    BoysPG = 1,
    GirlsPG = 2,
    CoLiving = 3,
    Hostel = 4,
    Other = 5
}

public enum RoomStatus
{
    Available = 1,
    Full = 2,
    Maintenance = 3
}

public enum BedStatus
{
    Vacant = 1,
    Occupied = 2,
    Reserved = 3,
    Maintenance = 4
}

public enum TenantStatus
{
    Active = 1,
    NoticePeriod = 2,
    Vacated = 3
}

public enum RegistrationStatus
{
    LinkGenerated = 1,
    FormSubmitted = 2,
    PendingVerification = 3,
    Approved = 4,
    Rejected = 5,
    Expired = 6,
    Revoked = 7
}

public enum DocumentType
{
    TenantPhoto = 1,
    IdentityDocument = 2,
    RentalAgreement = 3,
    Other = 4
}

public enum RentPaymentStatus
{
    Pending = 1,
    Partial = 2,
    Paid = 3,
    Overdue = 4
}

public enum PaymentMethod
{
    Cash = 1,
    Upi = 2,
    BankTransfer = 3,
    Card = 4,
    Other = 5
}

public enum ExpenseCategory
{
    Electricity = 1,
    Water = 2,
    Maintenance = 3,
    Cleaning = 4,
    Other = 5
}

public enum SubscriptionStatus
{
    Trial = 1,
    Active = 2,
    PaymentPending = 3,
    Expired = 4,
    Cancelled = 5,
    Suspended = 6
}

public enum BillingCycle
{
    Monthly = 1,
    Yearly = 2
}

public enum SubscriptionTransactionStatus
{
    Pending = 1,
    Paid = 2,
    Failed = 3,
    Refunded = 4
}

public enum NotificationType
{
    Trial7Days = 1,
    Trial3Days = 2,
    TrialExpired = 3,
    SubscriptionExpiring = 4,
    System = 5
}
