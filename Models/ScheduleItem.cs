using SmsScheduler.Enums;

namespace SmsScheduler.Models;

public class ScheduleItem
{
    public int Id { get; set; }

    // Telefono numeris
    public string PhoneNumber { get; set; } = string.Empty;

    // Pilna SMS žinutė iš Excel
    public string SmsText { get; set; } = string.Empty;

    // Papildoma informacija (nebūtina)
    public string DriverName { get; set; } = string.Empty;

    // Tabelio numeris — naudojamas vairuotojo paieškai
    public string? EmployeeNumber { get; set; }

    // Suderinamumui paliekame senus laukus
    public string RouteNumber { get; set; } = string.Empty;

    public string Direction { get; set; } = string.Empty;

    public DateTime WorkStart { get; set; } = DateTime.Now;

    public DateTime WorkEnd { get; set; } = DateTime.Now;

    public string? PartnerName { get; set; }

    // Siuntimo būsena
    public bool IsSmsSent { get; set; } = false;

    public ScheduleStatus Status { get; set; } = ScheduleStatus.Pending;

    public DateTime? SentAt { get; set; }
}