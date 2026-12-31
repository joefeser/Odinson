namespace Odinson.Benchmarks;

// The values of the large object: the same in each run, and of the lengths that such data has.
internal static class SampleAccount
{
    private const int ContactCount = 6;
    private const int InvoiceCount = 24;
    private const int LineCount = 5;
    private const int TicketCount = 12;

    private static readonly DateTimeOffset Start = new(2025, 3, 14, 9, 26, 53, 589, TimeSpan.FromHours(1));

    public static Account Create() => new()
    {
        Id = Identifier(1), Number = "AC-2025-004711", DisplayName = "Müller & Söhne", LegalName = "Müller & Söhne Feinmechanik GmbH",
        FirstName = "Jürgen", LastName = "Müller", Salutation = "Mr.", Email = "juergen.mueller@example.com", Phone = "+49 30 1234567",
        MobilePhone = "+49 170 7654321", Website = "https://www.example.com/de/start", Language = "de-DE", TimeZone = "Europe/Berlin", Currency = "EUR",
        Description = "Makes gears and small parts for watches. Known for \"on time\" delivery since 1921.",
        Notes = "Prefers a call before noon.\nDon't send samples without asking.\nLast visit: spring.",
        Status = AccountStatus.Active, Kind = AccountKind.Business, Rating = Rating.Gold, Industry = Industry.Retail,
        CreatedAt = Start, UpdatedAt = Start.AddDays(200), LastLoginAt = Start.AddDays(199), LastOrderAt = new DateTime(2025, 9, 20, 11, 5, 0, DateTimeKind.Utc),
        BirthDate = new DateOnly(1968, 7, 2), CustomerSince = new DateOnly(2011, 4, 1), PreferredCallTime = new TimeOnly(10, 30),
        CreatedBy = Identifier(2), UpdatedBy = Identifier(3), OwnerId = Identifier(4), CampaignId = Identifier(5),
        Version = 42, LoginCount = 318, OrderCount = 57, OpenTicketCount = 2, EmployeeCount = 85, LoyaltyPoints = 182_450, StorageUsed = 7_340_032_511, StorageLimit = 10_737_418_240,
        Balance = -1249.90m, CreditLimit = 25000m, TotalRevenue = 418_332.17m, AnnualRevenue = 12_500_000m, DiscountRate = 0.075m,
        Score = 87.25, ChurnRisk = 0.0317, Satisfaction = 4.6, Weight = 1.5f,
        IsActive = true, IsVerified = true, AcceptsMarketing = true, HasContract = true, TwoFactorEnabled = true,
        TaxId = "29/123/45678", VatNumber = "DE123456789", ReferralCode = "SPRING25", AvatarUrl = "https://cdn.example.com/avatars/4711/large.png", Source = "trade fair", ExternalId = "sf-0015f00000AbCdE",
        BillingAddress = Place("Uhrmacherstraße 12", "Berlin", 10115), ShippingAddress = Place("Am Güterbahnhof 3", "Potsdam", 14482),
        Company = new Company { Name = "Müller & Söhne", Department = "Purchasing", JobTitle = "Managing Director", FoundedYear = 1921, Headquarters = Place("Uhrmacherstraße 12", "Berlin", 10115), Brands = ["Präzisa", "Gearline", "MS 1921"] },
        PaymentMethod = new PaymentMethod { Provider = "visa", Last4 = "4242", ExpiryMonth = 11, ExpiryYear = 2028, IsDefault = true, BillingAddress = Place("Uhrmacherstraße 12", "Berlin", 10115) },
        Contract = new Contract { Id = Identifier(6), StartDate = new DateOnly(2024, 1, 1), EndDate = new DateOnly(2026, 12, 31), TermMonths = 36, AutoRenew = true, MonthlyFee = 499m, SignedBy = "Jürgen Müller", ServiceLevel = new ServiceLevel { Name = "Premium", UptimePercent = 99.95, ResponseMinutes = 30, Includes24x7 = true } },
        Contacts = [.. Enumerable.Range(1, ContactCount).Select(CreateContact)],
        Invoices = [.. Enumerable.Range(1, InvoiceCount).Select(CreateInvoice)],
        Tickets = [.. Enumerable.Range(1, TicketCount).Select(CreateTicket)],
        Tags = ["key account", "watchmaking", "germany", "net 30"], Segments = [3, 17, 42, 108],
        Attributes = new() { ["erpId"] = "100-4711", ["incoterm"] = "DAP", ["packaging"] = "neutral", ["salesRegion"] = "DACH", ["priceList"] = "B2B-2025" },
        Counters = new() { ["emailsSent"] = 412, ["emailsOpened"] = 287, ["calls"] = 36, ["visits"] = 4 },
    };

    private static Contact CreateContact(int number) => new()
    {
        Id = Identifier(100 + number), Name = number % 2 == 0 ? "Zoë Krüger" : $"Robert Smith {number}", Email = $"contact{number}@example.com", Phone = number % 3 == 0 ? null : $"+49 30 12345{number}",
        Role = number == 1 ? "Purchasing" : "Workshop", IsPrimary = number == 1, AddedAt = Start.AddDays(number * 11),
    };

    private static Invoice CreateInvoice(int number)
    {
        List<InvoiceLine> lines = [.. Enumerable.Range(1, LineCount).Select(line => CreateLine(number, line))];
        decimal subtotal = lines.Sum(static line => (line.Quantity * line.UnitPrice) - (line.Discount ?? 0));
        decimal tax = decimal.Round(subtotal * 0.19m, 2);
        bool isPaid = number % 4 != 0;
        return new Invoice
        {
            Id = Identifier(200 + number), Number = $"INV-2025-{number:00000}", Status = isPaid ? InvoiceStatus.Paid : InvoiceStatus.Sent, IssuedOn = new DateOnly(2025, 1, 5).AddDays(number * 12), DueOn = new DateOnly(2025, 2, 4).AddDays(number * 12),
            PaidAt = isPaid ? Start.AddDays(number * 13) : null, Subtotal = subtotal, Tax = tax, Total = subtotal + tax, Memo = number % 5 == 0 ? "Partial delivery, the rest follows." : null, Lines = lines,
        };
    }

    private static InvoiceLine CreateLine(int invoice, int line) => new()
    {
        Sku = $"GR-{(invoice * 37) + line:0000}-{line}", Description = line % 3 == 0 ? "Gear Ø 12 mm, \"fine\"" : "Brass gear, 24 teeth, polished", Quantity = 10 * line, UnitPrice = 1.35m * line, Discount = line == 2 ? 2.5m : null, Weight = line % 2 == 0 ? null : 0.125 * line,
    };

    private static Ticket CreateTicket(int number) => new()
    {
        Id = 9000 + number, Subject = $"Delivery {number} is late", Priority = (Priority)(number % 3),
        Body = "Hello,\n\nour last order has not arrived yet. The tracking page still says \"in transit\". Could you please find out where it is?\n\nBest regards\nJürgen Müller",
        OpenedAt = Start.AddDays(number * 9), ClosedAt = number > 2 ? Start.AddDays((number * 9) + 2) : null, AssigneeId = number % 2 == 0 ? Identifier(300 + number) : null, Labels = ["delivery", number % 2 == 0 ? "carrier" : "warehouse"],
    };

    private static Address Place(string street, string city, int postalCode) => new()
    {
        Street = street, City = city, PostalCode = $"{postalCode}", CountryCode = "DE", IsValidated = true, Location = new Location { Latitude = 52.531677 + (postalCode / 1e6), Longitude = 13.381777, Accuracy = 8.5 },
    };

    // Looks random and is always the same.
    private static Guid Identifier(int number)
    {
        uint x = (uint)number * 2654435761;
        return new Guid(x, (ushort)(x >> 7), (ushort)(0x4000 | (x & 0xFFF)), (byte)(0x80 | (x & 0x3F)), (byte)(x >> 3), (byte)(x >> 5), (byte)(x >> 9), (byte)(x >> 11), (byte)(x >> 13), (byte)(x >> 17), (byte)(x >> 19));
    }
}
