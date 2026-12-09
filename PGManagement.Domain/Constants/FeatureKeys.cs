namespace PGManagement.Domain.Constants;

public static class FeatureKeys
{
    // Basic Plan
    public const string CoreRooms = "Core.Rooms";
    public const string CoreTenants = "Core.Tenants";
    public const string CoreRentManual = "Core.RentManual";
    public const string CoreExpenses = "Core.Expenses";
    public const string CoreRegistrationLinks = "Core.RegistrationLinks";
    public const string CoreBasicSettings = "Core.BasicSettings";

    // Standard Plan
    public const string RentAutoGenerate = "Rent.AutoGenerate";
    public const string RentPartialPayments = "Rent.PartialPayments";
    public const string ManualWhatsAppReminders = "Notifications.ManualWhatsAppReminders";
    public const string TenantHistory = "Tenants.History";
    public const string ReportsStandard = "Reports.Standard";
    public const string ReportsExportExcelPdf = "Reports.ExportExcelPdf";

    // Premium Plan
    public const string ReportsAdvancedFinancial = "Reports.AdvancedFinancial";
    public const string MultiProperty = "Properties.Multi";
    public const string CombinedBusinessReports = "Reports.CombinedBusiness";
    public const string StaffManagement = "Staff.Management";
    public const string PrioritySupport = "Support.Priority";

    // Phase 2 upcoming integrations (configured in catalog, gated until Phase 2 integrations exist)
    public const string WhatsAppAutomation = "Notifications.WhatsAppAutomation";
    public const string OnlineRentPayment = "Rent.OnlinePayment";
}
