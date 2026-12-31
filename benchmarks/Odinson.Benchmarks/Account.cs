using System.Text.Json.Serialization;

namespace Odinson.Benchmarks;

// One large object as a customer database might send it: 79 members, nested up to three levels, with lists and dictionaries.
[Json(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public partial class Account
{
    public Guid Id { get; set; }
    public string Number { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string? LegalName { get; set; }
    public string? FirstName { get; set; }
    public string? MiddleName { get; set; }
    public string? LastName { get; set; }
    public string? Salutation { get; set; }
    public string? Suffix { get; set; }
    public string Email { get; set; } = "";
    public string? SecondaryEmail { get; set; }
    public string? Phone { get; set; }
    public string? MobilePhone { get; set; }
    public string? Fax { get; set; }
    public string? Website { get; set; }
    public string? Description { get; set; }
    public string? Notes { get; set; }
    public string Language { get; set; } = "";
    public string TimeZone { get; set; } = "";
    public string Currency { get; set; } = "";
    public AccountStatus Status { get; set; }
    public AccountKind Kind { get; set; }
    public Rating Rating { get; set; }
    public Industry? Industry { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public DateTimeOffset? LastLoginAt { get; set; }
    public DateTime? LastOrderAt { get; set; }
    public DateOnly? BirthDate { get; set; }
    public DateOnly CustomerSince { get; set; }
    public TimeOnly? PreferredCallTime { get; set; }
    public Guid CreatedBy { get; set; }
    public Guid UpdatedBy { get; set; }
    public Guid? OwnerId { get; set; }
    public Guid? ParentId { get; set; }
    public Guid? CampaignId { get; set; }
    public int Version { get; set; }
    public int LoginCount { get; set; }
    public int OrderCount { get; set; }
    public int OpenTicketCount { get; set; }
    public int? EmployeeCount { get; set; }
    public long LoyaltyPoints { get; set; }
    public long StorageUsed { get; set; }
    public long? StorageLimit { get; set; }
    public decimal Balance { get; set; }
    public decimal CreditLimit { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal? AnnualRevenue { get; set; }
    public decimal DiscountRate { get; set; }
    public double Score { get; set; }
    public double ChurnRisk { get; set; }
    public double? Satisfaction { get; set; }
    public float Weight { get; set; }
    public bool IsActive { get; set; }
    public bool IsVerified { get; set; }
    public bool IsTaxExempt { get; set; }
    public bool AcceptsMarketing { get; set; }
    public bool? HasContract { get; set; }
    public bool TwoFactorEnabled { get; set; }
    public string? TaxId { get; set; }
    public string? VatNumber { get; set; }
    public string? RegistrationNumber { get; set; }
    public string? ReferralCode { get; set; }
    public string? AvatarUrl { get; set; }
    public string? Source { get; set; }
    public string? ExternalId { get; set; }
    public Address BillingAddress { get; set; } = new();
    public Address? ShippingAddress { get; set; }
    public Company? Company { get; set; }
    public PaymentMethod? PaymentMethod { get; set; }
    public Contract? Contract { get; set; }
    public List<Contact> Contacts { get; set; } = [];
    public List<Invoice> Invoices { get; set; } = [];
    public List<Ticket> Tickets { get; set; } = [];
    public List<string> Tags { get; set; } = [];
    public int[] Segments { get; set; } = [];
    public Dictionary<string, string> Attributes { get; set; } = [];
    public Dictionary<string, int> Counters { get; set; } = [];
}

[Json(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public partial class Address
{
    public string Street { get; set; } = "";
    public string? AddressLine2 { get; set; }
    public string City { get; set; } = "";
    public string? State { get; set; }
    public string PostalCode { get; set; } = "";
    public string CountryCode { get; set; } = "";
    public bool IsValidated { get; set; }
    public Location? Location { get; set; }
}

[Json(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public partial class Location
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double? Accuracy { get; set; }
}

[Json(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public partial class Company
{
    public string Name { get; set; } = "";
    public string? Department { get; set; }
    public string? JobTitle { get; set; }
    public int? FoundedYear { get; set; }
    public Address? Headquarters { get; set; }
    public List<string> Brands { get; set; } = [];
}

[Json(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public partial class PaymentMethod
{
    public string Provider { get; set; } = "";
    public string Last4 { get; set; } = "";
    public int ExpiryMonth { get; set; }
    public int ExpiryYear { get; set; }
    public bool IsDefault { get; set; }
    public Address? BillingAddress { get; set; }
}

[Json(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public partial class Contract
{
    public Guid Id { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public int TermMonths { get; set; }
    public bool AutoRenew { get; set; }
    public decimal MonthlyFee { get; set; }
    public string? SignedBy { get; set; }
    public ServiceLevel? ServiceLevel { get; set; }
}

[Json(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public partial class ServiceLevel
{
    public string Name { get; set; } = "";
    public double UptimePercent { get; set; }
    public int ResponseMinutes { get; set; }
    public bool Includes24x7 { get; set; }
}

[Json(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public partial class Contact
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Phone { get; set; }
    public string? Role { get; set; }
    public bool IsPrimary { get; set; }
    public DateTimeOffset AddedAt { get; set; }
}

[Json(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public partial class Invoice
{
    public Guid Id { get; set; }
    public string Number { get; set; } = "";
    public InvoiceStatus Status { get; set; }
    public DateOnly IssuedOn { get; set; }
    public DateOnly DueOn { get; set; }
    public DateTimeOffset? PaidAt { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }
    public string? Memo { get; set; }
    public List<InvoiceLine> Lines { get; set; } = [];
}

[Json(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public partial class InvoiceLine
{
    public string Sku { get; set; } = "";
    public string Description { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal? Discount { get; set; }
    public double? Weight { get; set; }
}

[Json(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
public partial class Ticket
{
    public int Id { get; set; }
    public string Subject { get; set; } = "";
    public string Body { get; set; } = "";
    public Priority Priority { get; set; }
    public DateTimeOffset OpenedAt { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }
    public Guid? AssigneeId { get; set; }
    public List<string> Labels { get; set; } = [];
}

public enum AccountStatus { Pending, Active, Suspended, Closed }

public enum AccountKind { Person, Business, Government }

public enum Rating { None, Bronze, Silver, Gold }

public enum Industry { Retail, Health, Finance, Energy }

public enum InvoiceStatus { Draft, Sent, Paid, Overdue }

public enum Priority { Low, Normal, High }

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(Account))]
internal sealed partial class AccountContext : JsonSerializerContext;
