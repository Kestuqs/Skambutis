using SmsScheduler.Models;

namespace SmsScheduler.Interfaces;

public interface IScheduleRepository
{
    Task<IEnumerable<ScheduleItem>> GetAllAsync();
    Task<ScheduleItem?> GetByIdAsync(int id);
    Task AddAsync(ScheduleItem item);
    Task UpdateAsync(ScheduleItem item);
    Task DeleteAsync(int id);
    Task<IEnumerable<ScheduleItem>> GetPendingSchedulesAsync();

    // Paieška pagal vairuotojo vardą/pavardę arba tabelio numerį
    Task<IEnumerable<ScheduleItem>> SearchAsync(string query);
}