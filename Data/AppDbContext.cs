using Microsoft.EntityFrameworkCore;
using SmsScheduler.Models; // Svarbu: čia mes pasakome, kur ieškoti ScheduleItem

namespace SmsScheduler.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // Ši eilutė sukurs lentelę "Schedules" duomenų bazėje pagal ScheduleItem modelį
    public DbSet<ScheduleItem> Schedules { get; set; }
}