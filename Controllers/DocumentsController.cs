using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckFlow.Data;
using TruckFlow.Models;

namespace TruckFlow.Controllers;

public class DocumentsController(ApplicationDbContext db, IWebHostEnvironment environment) : BaseController(db)
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".pdf", ".png", ".jpg", ".jpeg", ".webp", ".doc", ".docx", ".xls", ".xlsx", ".txt", ".csv" };

    private const long MaxFileSize = 15 * 1024 * 1024;

    public async Task<IActionResult> Index(Guid? vehicleId, Guid? driverId, string? search, string? category, bool expiring = false, int page = 1)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        search = CleanSearch(search);

        var query = Db.Documents.Include(x => x.Vehicle).Include(x => x.Driver).Where(x => x.CompanyId == companyId);
        if (vehicleId.HasValue) query = query.Where(x => x.VehicleId == vehicleId);
        if (driverId.HasValue) query = query.Where(x => x.DriverId == driverId);
        if (!string.IsNullOrEmpty(search))
            query = query.Where(x => x.Name.Contains(search) || x.DocumentType.Contains(search) || x.Category.Contains(search));
        if (!string.IsNullOrEmpty(category)) query = query.Where(x => x.Category == category);
        if (expiring)
        {
            var today = DateTime.Today;
            query = query.Where(x => x.ValidTo != null && x.ValidTo <= today.AddDays(30));
        }

        var documents = await query.OrderByDescending(x => x.UploadedAt).ToListAsync();
        ViewData["Title"] = "Документи";
        ViewBag.VehicleId = vehicleId;
        ViewBag.DriverId = driverId;
        ViewBag.Search = search;
        ViewBag.Category = category;
        ViewBag.Expiring = expiring;
        ViewBag.Vehicles = await Db.Vehicles.Where(x => x.CompanyId == companyId).OrderBy(x => x.RegistrationNumber).ToListAsync();
        ViewBag.Drivers = await Db.Drivers.Where(x => x.CompanyId == companyId).OrderBy(x => x.FullName).ToListAsync();
        ViewBag.Categories = await Db.Documents.Where(x => x.CompanyId == companyId && x.Category != "")
            .Select(x => x.Category).Distinct().OrderBy(x => x).ToListAsync();
        return View(PagedResult<StoredDocument>.Create(documents, NormalizePage(page), 20));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(IFormFile? file, Guid? vehicleId, Guid? driverId, string? category, string? documentType,
        DateTime? validFrom, DateTime? validTo)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        if (vehicleId.HasValue && !await Db.Vehicles.AnyAsync(x => x.Id == vehicleId && x.CompanyId == companyId))
            return NotFound();
        if (driverId.HasValue && !await Db.Drivers.AnyAsync(x => x.Id == driverId && x.CompanyId == companyId))
            return NotFound();

        if (file is null || file.Length == 0)
        {
            Error("Оберіть файл для завантаження.");
            return RedirectToAction(nameof(Index), new { vehicleId, driverId });
        }

        var extension = Path.GetExtension(file.FileName);
        if (!AllowedExtensions.Contains(extension))
        {
            Error("Цей тип файлу не підтримується.");
            return RedirectToAction(nameof(Index), new { vehicleId, driverId });
        }
        if (file.Length > MaxFileSize)
        {
            Error("Максимальний розмір файлу — 15 МБ.");
            return RedirectToAction(nameof(Index), new { vehicleId, driverId });
        }
        if (validFrom.HasValue && validTo.HasValue && validTo < validFrom)
        {
            Error("Дата завершення не може бути раніше дати початку.");
            return RedirectToAction(nameof(Index), new { vehicleId, driverId });
        }

        var uploadDirectory = UploadDirectory();
        Directory.CreateDirectory(uploadDirectory);
        var storedName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        await using (var stream = System.IO.File.Create(Path.Combine(uploadDirectory, storedName)))
            await file.CopyToAsync(stream);

        Db.Documents.Add(new StoredDocument
        {
            CompanyId = companyId.Value,
            VehicleId = vehicleId,
            DriverId = driverId,
            Name = Path.GetFileName(file.FileName),
            Category = category?.Trim() ?? "",
            DocumentType = documentType?.Trim() ?? "",
            ValidFrom = validFrom,
            ValidTo = validTo,
            FilePath = storedName,
            ContentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType,
            Size = file.Length
        });
        await Db.SaveChangesAsync();
        Success("Документ завантажено.");
        return RedirectToAction(nameof(Index), new { vehicleId, driverId });
    }

    public async Task<IActionResult> Download(Guid id)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var document = await Db.Documents.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (document is null) return NotFound();

        var path = ResolveExistingPath(document.FilePath);
        if (path is null) return NotFound();
        return PhysicalFile(path, document.ContentType, document.Name);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var document = await Db.Documents.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (document is null) return NotFound();

        var path = ResolveExistingPath(document.FilePath);
        if (path is not null)
        {
            try { System.IO.File.Delete(path); }
            catch (IOException) { }
        }
        Db.Documents.Remove(document);
        await Db.SaveChangesAsync();
        Success("Документ видалено.");
        return RedirectToAction(nameof(Index));
    }

    private string UploadDirectory() => Path.Combine(environment.ContentRootPath, "App_Data", "uploads");

    private string? ResolveExistingPath(string storedName)
    {
        if (string.IsNullOrWhiteSpace(storedName)) return null;
        var fileName = Path.GetFileName(storedName);
        var primary = Path.Combine(UploadDirectory(), fileName);
        if (System.IO.File.Exists(primary)) return primary;
        var legacy = Path.Combine(environment.WebRootPath, "uploads", fileName);
        return System.IO.File.Exists(legacy) ? legacy : null;
    }
}
