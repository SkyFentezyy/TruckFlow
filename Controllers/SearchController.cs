using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TruckFlow.Data;
using TruckFlow.Models;

namespace TruckFlow.Controllers;

public class SearchController(ApplicationDbContext db) : BaseController(db)
{
    public async Task<IActionResult> Index(string? q)
    {
        var companyId = await CompanyIdAsync();
        if (companyId is null) return SetupRequired();
        var query = CleanSearch(q);
        var vm = new SearchViewModel { Query = query ?? "" };

        if (!string.IsNullOrEmpty(query))
        {
            vm.Clients = await Db.Clients.Where(x => x.CompanyId == companyId &&
                    (x.Name.Contains(query) || x.Phone.Contains(query) || x.Email.Contains(query) ||
                     x.ContactPerson.Contains(query) || x.TaxId.Contains(query)))
                .OrderBy(x => x.Name).Take(15).ToListAsync();

            vm.Orders = await Db.Orders.Include(x => x.Client).Where(x => x.CompanyId == companyId &&
                    (x.OrderNumber.Contains(query) || x.Cargo.Contains(query) || x.Origin.Contains(query) ||
                     x.Destination.Contains(query) || (x.Client != null && x.Client.Name.Contains(query))))
                .OrderByDescending(x => x.LoadingDate).Take(15).ToListAsync();

            vm.Drivers = await Db.Drivers.Include(x => x.Vehicle).Where(x => x.CompanyId == companyId &&
                    (x.FullName.Contains(query) || (x.Phone != null && x.Phone.Contains(query)) ||
                     (x.Email != null && x.Email.Contains(query)) || x.LicenseNumber.Contains(query)))
                .OrderBy(x => x.FullName).Take(15).ToListAsync();

            vm.Vehicles = await Db.Vehicles.Where(x => x.CompanyId == companyId &&
                    (x.RegistrationNumber.Contains(query) || x.MakeModel.Contains(query) || x.Type.Contains(query)))
                .OrderBy(x => x.RegistrationNumber).Take(15).ToListAsync();

            vm.Documents = await Db.Documents.Include(x => x.Vehicle).Include(x => x.Driver).Where(x => x.CompanyId == companyId &&
                    (x.Name.Contains(query) || x.DocumentType.Contains(query) || x.Category.Contains(query)))
                .OrderByDescending(x => x.UploadedAt).Take(15).ToListAsync();

            vm.Tasks = await Db.Tasks.Include(x => x.Driver).Where(x => x.CompanyId == companyId &&
                    (x.Title.Contains(query) || x.Details.Contains(query)))
                .OrderBy(x => x.DueDate).Take(15).ToListAsync();
        }

        ViewData["Title"] = "Пошук";
        return View(vm);
    }
}
