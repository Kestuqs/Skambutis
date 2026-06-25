using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using SmsScheduler.Enums;
using SmsScheduler.Interfaces;
using SmsScheduler.Models;

namespace SmsScheduler.Controllers;

public class HomeController : Controller
{
    private readonly IScheduleRepository _repository;
    private readonly ISmsService _smsService;

    public HomeController(IScheduleRepository repository, ISmsService smsService)
    {
        _repository = repository;
        _smsService = smsService;
    }

    // ── INDEX ────────────────────────────────────────────────────────────────

    public async Task<IActionResult> Index()
    {
        var schedules = await _repository.GetAllAsync();
        return View(schedules.OrderByDescending(x => x.Id));
    }

    // ── CREATE ───────────────────────────────────────────────────────────────

    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Create(ScheduleItem item)
    {
        if (!ModelState.IsValid)
            return View(item);

        // Telefono formatas kaip Excel importui
        if (!string.IsNullOrWhiteSpace(item.PhoneNumber))
        {
            item.PhoneNumber = item.PhoneNumber.Trim();

            if (item.PhoneNumber.StartsWith("0") &&
                item.PhoneNumber.Length == 9)
            {
                item.PhoneNumber =
                    "+370" + item.PhoneNumber.Substring(1);
            }
        }

        // SMS tekstas sugeneruojamas automatiškai
        item.SmsText =
            $"Sveiki {item.DriverName}, " +
            $"dirbsite maršrutu {item.RouteNumber}. " +
            $"{item.Direction}. " +
            $"Pradžia {item.WorkStart:yyyy-MM-dd HH:mm}. " +
            $"Pabaiga {item.WorkEnd:yyyy-MM-dd HH:mm}.";

        // kaip Excel
        item.Status = ScheduleStatus.Pending;

        item.SentAt = null;

        await _repository.AddAsync(item);

        TempData["Pranešimas"] =
            $"✅ Įrašas sukurtas ir paruoštas siuntimui";

        return RedirectToAction(nameof(Index));
    }

    // ── IMPORT ───────────────────────────────────────────────────────────────

    [HttpGet]
    public IActionResult Import() => View();

    [HttpPost]
    public async Task<IActionResult> Import(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            ModelState.AddModelError("", "Pasirinkite Excel failą.");
            return View();
        }

        int importuota = 0;
        int praleista = 0;

        try
        {
            using var stream = file.OpenReadStream();
            using var workbook = new XLWorkbook(stream);
            var sheet = workbook.Worksheet(1);

            // Nėra antraštės — pradedame nuo 1-os eilutės
            foreach (var row in sheet.RowsUsed())
            {
                var telefonas = row.Cell(1).GetString().Trim();
                var zinute = row.Cell(2).GetString().Trim();

                if (string.IsNullOrWhiteSpace(telefonas) ||
                    string.IsNullOrWhiteSpace(zinute))
                {
                    praleista++;
                    continue;
                }

                // 069... → +37069...
                if (telefonas.StartsWith("0") && telefonas.Length == 9)
                    telefonas = "+370" + telefonas.Substring(1);

                // Vairuotojo vardas yra žinutės pradžioje, iki pirmo kablelio
                // Pvz: "Stasiulionyte J., 2026-06-26 dirbsite..." → "Stasiulionyte J."
                var vardas = string.Empty;
                var kablelioVieta = zinute.IndexOf(',');
                if (kablelioVieta > 0)
                    vardas = zinute.Substring(0, kablelioVieta).Trim();

                var item = new ScheduleItem
                {
                    PhoneNumber = telefonas,
                    SmsText = zinute,
                    DriverName = vardas,
                    RouteNumber = string.Empty,
                    Direction = string.Empty,
                    WorkStart = DateTime.Now,
                    WorkEnd = DateTime.Now,
                    Status = ScheduleStatus.Pending
                };

                await _repository.AddAsync(item);
                importuota++;
            }

            TempData["Pranešimas"] = praleista > 0
                ? $"✅ Importuota: {importuota} | ⚠️ Praleista: {praleista}"
                : $"✅ Importuota: {importuota} įrašų";

            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", $"Failo klaida: {ex.Message}");
            return View();
        }
    }

    // ── SIŲSTI VIENĄ ─────────────────────────────────────────────────────────

    [HttpPost]
    public async Task<IActionResult> SendSms(int id)
    {
        var item = await _repository.GetByIdAsync(id);
        if (item == null) return NotFound();

        bool ok = await _smsService.SendSmsAsync(item.PhoneNumber, item.SmsText);

        item.Status = ok ? ScheduleStatus.Sent : ScheduleStatus.Failed;
        item.SentAt = ok ? DateTime.Now : null;
        await _repository.UpdateAsync(item);

        TempData["Pranešimas"] = ok
            ? $"✅ SMS išsiųsta → {item.PhoneNumber}"
            : $"❌ Siuntimas nepavyko → {item.PhoneNumber}";

        return RedirectToAction(nameof(Index));
    }

    // ── SIŲSTI VISUS PENDING ─────────────────────────────────────────────────

    [HttpPost]
    public async Task<IActionResult> SendAll()
    {
        var pending = (await _repository.GetAllAsync())
            .Where(x => x.Status == ScheduleStatus.Pending)
            .ToList();

        int ok = 0, fail = 0;

        foreach (var item in pending)
        {
            bool sent = await _smsService.SendSmsAsync(item.PhoneNumber, item.SmsText);
            item.Status = sent ? ScheduleStatus.Sent : ScheduleStatus.Failed;
            item.SentAt = sent ? DateTime.Now : null;
            await _repository.UpdateAsync(item);
            if (sent) ok++; else fail++;
        }

        TempData["Pranešimas"] = $"✅ Išsiųsta: {ok} | ❌ Klaidos: {fail}";
        return RedirectToAction(nameof(Index));
    }

    // ── SIŲSTI PASIRINKTUS ───────────────────────────────────────────────────

    [HttpPost]
    public async Task<IActionResult> SendSelected(int[] selectedIds)
    {
        if (selectedIds == null || selectedIds.Length == 0)
        {
            TempData["Pranešimas"] = "⚠️ Nieko nepasirinkta";
            return RedirectToAction(nameof(Index));
        }

        int ok = 0, fail = 0;

        foreach (var id in selectedIds)
        {
            var item = await _repository.GetByIdAsync(id);
            if (item == null || item.Status == ScheduleStatus.Sent) continue;

            bool sent = await _smsService.SendSmsAsync(item.PhoneNumber, item.SmsText);
            item.Status = sent ? ScheduleStatus.Sent : ScheduleStatus.Failed;
            item.SentAt = sent ? DateTime.Now : null;
            await _repository.UpdateAsync(item);
            if (sent) ok++; else fail++;
        }

        TempData["Pranešimas"] = $"✅ Išsiųsta: {ok} | ❌ Klaidos: {fail}";
        return RedirectToAction(nameof(Index));
    }

    // ── IŠTRINTI VIENĄ ───────────────────────────────────────────────────────

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        await _repository.DeleteAsync(id);
        return RedirectToAction(nameof(Index));
    }

    // ── IŠTRINTI PASIRINKTUS ─────────────────────────────────────────────────

    [HttpPost]
    public async Task<IActionResult> DeleteSelected(int[] selectedIds)
    {
        if (selectedIds == null || selectedIds.Length == 0)
            return RedirectToAction(nameof(Index));

        foreach (var id in selectedIds)
            await _repository.DeleteAsync(id);

        TempData["Pranešimas"] = $"🗑️ Ištrinta: {selectedIds.Length} įrašų";
        return RedirectToAction(nameof(Index));
    }

    // ── PAIEŠKA — vairuotojas pagal vardą/pavardę arba tabelio numerį ────────

    [HttpGet]
    public IActionResult Search()
    {
        return View(new List<ScheduleItem>());
    }

    [HttpPost]
    public async Task<IActionResult> Search(string query)
    {
        var results = await _repository.SearchAsync(query);
        ViewData["Query"] = query;
        return View(results);
    }

    // Siųsti SMS tiesiai iš paieškos rezultatų, grįžti atgal į TĄ PAČIĄ paiešką
    [HttpPost]
    public async Task<IActionResult> SendSmsFromSearch(int id, string query)
    {
        var item = await _repository.GetByIdAsync(id);
        if (item != null)
        {
            bool ok = await _smsService.SendSmsAsync(item.PhoneNumber, item.SmsText);
            item.Status = ok ? ScheduleStatus.Sent : ScheduleStatus.Failed;
            item.SentAt = ok ? DateTime.Now : null;
            await _repository.UpdateAsync(item);

            TempData["Pranešimas"] = ok
                ? $"✅ SMS išsiųsta → {item.PhoneNumber}"
                : $"❌ Siuntimas nepavyko → {item.PhoneNumber}";
        }

        var results = await _repository.SearchAsync(query);
        ViewData["Query"] = query;
        return View("Search", results);
    }

    // ── DEBUG — laikinas, ištrinti kai veiks ─────────────────────────────────────
    [HttpPost]
    public async Task<IActionResult> DebugExcel(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return Content("Failas tuščias");

        using var stream = file.OpenReadStream();
        using var workbook = new XLWorkbook(stream);
        var sheet = workbook.Worksheet(1);

        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"Lapas: {sheet.Name}");
        sb.AppendLine($"Naudojamos eilutės: {sheet.RowsUsed().Count()}");
        sb.AppendLine("─────────────────────────────────────────");

        // Pirmos 5 eilutės (su antrašte)
        foreach (var row in sheet.RowsUsed().Take(100))
        {
            sb.AppendLine($"\n=== Eilutė {row.RowNumber()} ===");
            for (int i = 1; i <= 8; i++)
            {
                var cell = row.Cell(i);
                sb.AppendLine(
                    $"  [{i}] Tipas={cell.DataType,-12} " +
                    $"Reikšmė='{cell.GetString()}' " +
                    $"RawValue='{cell.CachedValue}'");
            }
        }

        return Content(sb.ToString(), "text/plain; charset=utf-8");
    }
    // ── IŠTRINTI VISUS ĮRAŠUS ─────────────────────────────────────────────────────
    [HttpPost]
    public async Task<IActionResult> DeleteAll()
    {
        var visi = await _repository.GetAllAsync();
        foreach (var item in visi)
            await _repository.DeleteAsync(item.Id);

        TempData["Pranešimas"] = $"🗑️ Ištrinta visi {visi.Count()} įrašai";
        return RedirectToAction(nameof(Index));
    }
}
