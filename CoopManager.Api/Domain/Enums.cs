namespace CoopManager.Api.Domain;

public enum MemberRole
{
    Member = 1,
    Treasurer = 2,
    Admin = 3
}

public enum DueStatus
{
    Pending = 1,
    PartiallyPaid = 2,
    Paid = 3,
    Overdue = 4
}

public enum PaymentMethod
{
    BankTransfer = 1,
    Card = 2,
    Ussd = 3,
    Cash = 4
}
