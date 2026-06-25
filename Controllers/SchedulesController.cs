using Microsoft.AspNetCore.Mvc;
using SmsScheduler.Interfaces;
using SmsScheduler.Models;

namespace SmsScheduler.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SchedulesController : ControllerBase
{
    private readonly IScheduleRepository _repository;

    public SchedulesController(IScheduleRepository repository)
    {
        _repository = repository;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ScheduleItem>>> GetSchedules()
    {
        return Ok(await _repository.GetAllAsync());
    }

    [HttpPost]
    public async Task<ActionResult<ScheduleItem>> CreateSchedule(ScheduleItem item)
    {
        await _repository.AddAsync(item);
        return CreatedAtAction(nameof(GetSchedules), new { id = item.Id }, item);
    }
}