using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PGManagement.Application.Common.Interfaces;
using PGManagement.Domain.Entities;
using PGManagement.Domain.Enums;

namespace PGManagement.Infrastructure.Persistence;

public static class DevDemoDataSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var secureTokenService = scope.ServiceProvider.GetRequiredService<ISecureTokenService>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DevDemoDataSeeder");

        await db.Database.MigrateAsync();

        var superAdminExists = await db.OwnerUsers
            .IgnoreQueryFilters()
            .AnyAsync(u => u.Email == "superadmin@pgmanager.local");

        if (!superAdminExists)
        {
            var platformOrg = new Organization
            {
                Name = "PG Manager Platform",
                SubscriptionPlan = "Platform",
                IsActive = true
            };

            var superAdmin = new OwnerUser
            {
                OrganizationId = platformOrg.Id,
                Organization = platformOrg,
                FullName = "Platform Super Admin",
                Email = "superadmin@pgmanager.local",
                PhoneNumber = "9000000001",
                PasswordHash = passwordHasher.Hash("Admin@12345"),
                Role = UserRole.SuperAdmin,
                IsActive = true
            };

            db.Organizations.Add(platformOrg);
            db.OwnerUsers.Add(superAdmin);
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded Super Admin account: superadmin@pgmanager.local / Admin@12345");
        }

        var demoExists = await db.OwnerUsers
            .IgnoreQueryFilters()
            .AnyAsync(u => u.Email == "demo@pgmanager.local");
        if (demoExists)
        {
            return;
        }

        var nowUtc = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(nowUtc);

        var premiumPlan = await db.SubscriptionPlans
            .FirstOrDefaultAsync(p => p.Code == "Premium");

        var org = new Organization
        {
            Name = "Shanti Residency PG (Demo)",
            SubscriptionPlan = "Premium",
            HasUsedIntroductoryTrial = true,
            IsActive = true
        };

        var owner = new OwnerUser
        {
            OrganizationId = org.Id,
            Organization = org,
            FullName = "Ramesh Nair (Demo)",
            Email = "demo@pgmanager.local",
            PhoneNumber = "9876500001",
            PasswordHash = passwordHasher.Hash("Demo@12345"),
            Role = UserRole.Owner,
            IsActive = true
        };

        var prop1 = new Property
        {
            OrganizationId = org.Id,
            Name = "Shanti Gents PG - Koramangala",
            PropertyType = PropertyType.BoysPG,
            AddressLine1 = "24, 6th Block, 100ft Road",
            City = "Bengaluru",
            State = "Karnataka",
            PinCode = "560095",
            ContactNumber = "9876500001",
            TotalFloors = 3,
            Description = "Wi-Fi, 3-time homestyle meals, power backup, and CCTV security.",
            DefaultRentDueDay = 5,
            DefaultSecurityDeposit = 10000m,
            IsActive = true
        };

        var prop2 = new Property
        {
            OrganizationId = org.Id,
            Name = "Shanti Ladies Hostel - HSR",
            PropertyType = PropertyType.GirlsPG,
            AddressLine1 = "18, Sector 2, 27th Main",
            City = "Bengaluru",
            State = "Karnataka",
            PinCode = "560102",
            ContactNumber = "9876500002",
            TotalFloors = 4,
            Description = "24/7 warden, biometric entry, laundry, and study lounge.",
            DefaultRentDueDay = 5,
            DefaultSecurityDeposit = 12000m,
            IsActive = true
        };

        var room101 = CreateRoomWithBeds(org.Id, prop1.Id, "101", "1st", 3, 8500m);
        var room102 = CreateRoomWithBeds(org.Id, prop1.Id, "102", "1st", 2, 9500m);
        var room201 = CreateRoomWithBeds(org.Id, prop2.Id, "201", "2nd", 3, 9000m);
        var room202 = CreateRoomWithBeds(org.Id, prop2.Id, "202", "2nd", 2, 10000m);

        var rooms = new[] { room101, room102, room201, room202 };
        var allBeds = rooms.SelectMany(r => r.Beds).ToList();

        var tenants = new List<Tenant>
        {
            AllocateTenant(org.Id, prop1.Id, room101, room101.Beds.ElementAt(0), "Arjun Mehta", "9810011101", today.AddMonths(-4), 8500m, 10000m),
            AllocateTenant(org.Id, prop1.Id, room101, room101.Beds.ElementAt(1), "Karthik Rao", "9810011102", today.AddMonths(-3), 8500m, 10000m),
            AllocateTenant(org.Id, prop1.Id, room102, room102.Beds.ElementAt(0), "Siddharth Jain", "9810011103", today.AddMonths(-2), 9500m, 10000m),
            AllocateTenant(org.Id, prop2.Id, room201, room201.Beds.ElementAt(0), "Ananya Iyer", "9810011104", today.AddMonths(-5), 9000m, 12000m),
            AllocateTenant(org.Id, prop2.Id, room201, room201.Beds.ElementAt(1), "Priya Kulkarni", "9810011105", today.AddMonths(-1), 9000m, 12000m),
            AllocateTenant(org.Id, prop2.Id, room202, room202.Beds.ElementAt(0), "Sneha Reddy", "9810011106", today.AddMonths(-2), 10000m, 12000m, TenantStatus.NoticePeriod),
        };

        var dueDay = new DateOnly(today.Year, today.Month, Math.Min(5, DateTime.DaysInMonth(today.Year, today.Month)));
        var rentRecords = new List<RentRecord>();
        var rentPayments = new List<RentPayment>();

        for (var i = 0; i < tenants.Count; i++)
        {
            var t = tenants[i];
            var paidAmount = i < 3 ? t.MonthlyRent : (i == 3 ? 4500m : 0m);
            var status = paidAmount >= t.MonthlyRent
                ? RentPaymentStatus.Paid
                : (paidAmount > 0 ? RentPaymentStatus.Partial : RentPaymentStatus.Pending);

            var rec = new RentRecord
            {
                OrganizationId = org.Id,
                PropertyId = t.PropertyId,
                TenantId = t.Id,
                BillingYear = today.Year,
                BillingMonth = today.Month,
                DueAmount = t.MonthlyRent,
                PaidAmount = paidAmount,
                DueDate = dueDay,
                Status = status
            };
            rentRecords.Add(rec);

            if (paidAmount > 0)
            {
                rentPayments.Add(new RentPayment
                {
                    OrganizationId = org.Id,
                    PropertyId = t.PropertyId,
                    TenantId = t.Id,
                    RentRecordId = rec.Id,
                    Amount = paidAmount,
                    PaymentDate = today.AddDays(-i),
                    PaymentMethod = i % 2 == 0 ? PaymentMethod.Upi : PaymentMethod.BankTransfer,
                    ReferenceNumber = $"DEMO-TXN-{1000 + i}",
                    Notes = "Demo seed payment",
                    RecordedByUserId = owner.Id
                });
            }
        }

        var expenses = new List<Expense>
        {
            new() { OrganizationId = org.Id, PropertyId = prop1.Id, Category = ExpenseCategory.Electricity, Amount = 6400m, ExpenseDate = today.AddDays(-6), Description = "BESCOM monthly electricity bill", RecordedByUserId = owner.Id },
            new() { OrganizationId = org.Id, PropertyId = prop1.Id, Category = ExpenseCategory.Cleaning, Amount = 3500m, ExpenseDate = today.AddDays(-4), Description = "Housekeeping & common area cleaning", RecordedByUserId = owner.Id },
            new() { OrganizationId = org.Id, PropertyId = prop2.Id, Category = ExpenseCategory.Water, Amount = 2800m, ExpenseDate = today.AddDays(-3), Description = "Water tanker & BWSSB charges", RecordedByUserId = owner.Id },
            new() { OrganizationId = org.Id, PropertyId = prop2.Id, Category = ExpenseCategory.Maintenance, Amount = 1950m, ExpenseDate = today.AddDays(-1), Description = "Geyser servicing & plumbing check", RecordedByUserId = owner.Id },
        };

        var demoRegToken = secureTokenService.GenerateUrlToken();
        var pendingReg = new TenantRegistration
        {
            OrganizationId = org.Id,
            PropertyId = prop1.Id,
            PreferredRoomId = room101.Id,
            PreferredBedId = room101.Beds.ElementAt(2).Id,
            TokenHash = secureTokenService.HashToken(demoRegToken),
            ExpiresAtUtc = nowUtc.AddDays(3),
            Status = RegistrationStatus.FormSubmitted,
            SubmittedAtUtc = nowUtc.AddHours(-2),
            FullName = "Rohan Deshmukh (Demo Applicant)",
            MobileNumber = "9810099988",
            Email = "rohan.demo@example.com",
            CurrentAddress = "14 Indiranagar 2nd Stage",
            PermanentAddress = "88 Shivajinagar, Pune",
            City = "Pune",
            State = "Maharashtra",
            PinCode = "411005",
            EmergencyContactName = "Prakash Deshmukh",
            EmergencyContactRelationship = "Father",
            EmergencyContactNumber = "9810099900",
            ExpectedJoiningDate = today.AddDays(2)
        };

        var audit = new AuditLog
        {
            OrganizationId = org.Id,
            ActorUserId = owner.Id,
            Action = "DemoDataSeeded",
            EntityName = nameof(Organization),
            EntityId = org.Id,
            DetailsJson = "{\"note\":\"Fictional development demo dataset\"}"
        };

        db.Organizations.Add(org);
        db.OwnerUsers.Add(owner);
        if (premiumPlan is not null)
        {
            db.OrganizationSubscriptions.Add(new OrganizationSubscription
            {
                OrganizationId = org.Id,
                SubscriptionPlanId = premiumPlan.Id,
                Status = SubscriptionStatus.Trial,
                BillingCycle = BillingCycle.Monthly,
                StartDateUtc = nowUtc,
                EndDateUtc = nowUtc.AddDays(30),
                TrialEndsAtUtc = nowUtc.AddDays(30),
                IsTrialUsed = true,
                AdminNotes = "Seeded development demo Premium trial."
            });
        }
        db.Properties.AddRange(prop1, prop2);
        db.Rooms.AddRange(rooms);
        db.Beds.AddRange(allBeds);
        db.Tenants.AddRange(tenants);
        db.RentRecords.AddRange(rentRecords);
        db.RentPayments.AddRange(rentPayments);
        db.Expenses.AddRange(expenses);
        db.TenantRegistrations.Add(pendingReg);
        db.AuditLogs.Add(audit);

        await db.SaveChangesAsync();

        logger.LogInformation("Seeded fictional demo data. Demo Owner Login: demo@pgmanager.local / Demo@12345");
    }

    private static Room CreateRoomWithBeds(
        Guid orgId,
        Guid propertyId,
        string roomNumber,
        string floor,
        int totalBeds,
        decimal rentPerBed)
    {
        var room = new Room
        {
            OrganizationId = orgId,
            PropertyId = propertyId,
            RoomNumber = roomNumber,
            Floor = floor,
            TotalBeds = totalBeds,
            MonthlyRentPerBed = rentPerBed,
            Status = RoomStatus.Available
        };

        for (var i = 1; i <= totalBeds; i++)
        {
            room.Beds.Add(new Bed
            {
                OrganizationId = orgId,
                PropertyId = propertyId,
                RoomId = room.Id,
                BedLabel = $"Bed {i}",
                Status = BedStatus.Vacant
            });
        }

        return room;
    }

    private static Tenant AllocateTenant(
        Guid orgId,
        Guid propertyId,
        Room room,
        Bed bed,
        string fullName,
        string mobile,
        DateOnly joiningDate,
        decimal rent,
        decimal deposit,
        TenantStatus status = TenantStatus.Active)
    {
        bed.Status = BedStatus.Occupied;
        room.Status = room.Beds.Any(b => b.Status == BedStatus.Vacant)
            ? RoomStatus.Available
            : RoomStatus.Full;

        return new Tenant
        {
            OrganizationId = orgId,
            PropertyId = propertyId,
            RoomId = room.Id,
            BedId = bed.Id,
            FullName = fullName,
            MobileNumber = mobile,
            CurrentAddress = "Bengaluru",
            PermanentAddress = "India",
            EmergencyContactName = "Family Contact",
            EmergencyContactRelationship = "Parent",
            EmergencyContactNumber = "9800000000",
            JoiningDate = joiningDate,
            MonthlyRent = rent,
            SecurityDeposit = deposit,
            Status = status
        };
    }
}
