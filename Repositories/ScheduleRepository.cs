using Microsoft.EntityFrameworkCore;
using SmsScheduler.Data;
using SmsScheduler.Interfaces;
using SmsScheduler.Models;
using SmsScheduler.Enums;

namespace SmsScheduler.Repositories;

public class ScheduleRepository : IScheduleRepository
{
    private readonly AppDbContext _context;

    public ScheduleRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<ScheduleItem>> GetAllAsync() => await _context.Schedules.ToListAsync();

    public async Task<ScheduleItem?> GetByIdAsync(int id) => await _context.Schedules.FindAsync(id);

    public async Task AddAsync(ScheduleItem item)
    {
        await _context.Schedules.AddAsync(item);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(ScheduleItem item)
    {
        _context.Schedules.Update(item);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var item = await _context.Schedules.FindAsync(id);
        if (item != null)
        {
            _context.Schedules.Remove(item);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<IEnumerable<ScheduleItem>> GetPendingSchedulesAsync()
    {
        return await _context.Schedules
            .Where(s => s.Status == ScheduleStatus.Pending && s.WorkStart <= DateTime.Now.AddHours(2))
            .ToListAsync();
    }

    // ── PAIEŠKA — vardas/pavardė ARBA tabelio numeris ────────────────────────
    public async Task<IEnumerable<ScheduleItem>> SearchAsync(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return new List<ScheduleItem>();

        var trimmed = query.Trim();

        return await _context.Schedules
            .Where(s =>
                s.DriverName.Contains(trimmed) ||
                (s.EmployeeNumber != null && s.EmployeeNumber.Contains(trimmed)))
            .OrderByDescending(s => s.WorkStart)
            .ToListAsync();
    }
}