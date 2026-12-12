using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TruckFlow.Models;

namespace TruckFlow.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Driver> Drivers => Set<Driver>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<TransportOrder> Orders => Set<TransportOrder>();
    public DbSet<OrderStatusChange> OrderStatusChanges => Set<OrderStatusChange>();
    public DbSet<MaintenanceRecord> MaintenanceRecords => Set<MaintenanceRecord>();
    public DbSet<StoredDocument> Documents => Set<StoredDocument>();
    public DbSet<TripTask> Tasks => Set<TripTask>();
    public DbSet<TripCalculation> TripCalculations => Set<TripCalculation>();

    public override int SaveChanges()
    {
        NormalizeDateTimes();
        NormalizeStrings();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        NormalizeDateTimes();
        NormalizeStrings();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void NormalizeStrings()
    {
        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified)) continue;

            foreach (var property in entry.Properties)
            {
                if (property.Metadata.ClrType != typeof(string)) continue;
                if (property.Metadata.IsNullable) continue;
                if (property.CurrentValue is null) property.CurrentValue = "";
            }
        }
    }

    private void NormalizeDateTimes()
    {
        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified)) continue;

            foreach (var property in entry.Properties)
            {
                if (property.Metadata.ClrType != typeof(DateTime) &&
                    property.Metadata.ClrType != typeof(DateTime?)) continue;
                if (property.CurrentValue is not DateTime value) continue;

                var storeType = property.Metadata.GetColumnType();
                if (string.IsNullOrEmpty(storeType))
                {
                    if (value.Kind != DateTimeKind.Utc)
                        property.CurrentValue = value.Kind == DateTimeKind.Local
                            ? value.ToUniversalTime()
                            : DateTime.SpecifyKind(value, DateTimeKind.Utc);
                }
                else if (storeType.Contains("with time zone", StringComparison.OrdinalIgnoreCase))
                {
                    if (value.Kind != DateTimeKind.Utc)
                        property.CurrentValue = value.Kind == DateTimeKind.Local
                            ? value.ToUniversalTime()
                            : DateTime.SpecifyKind(value, DateTimeKind.Utc);
                }
                else if (storeType.Contains("without time zone", StringComparison.OrdinalIgnoreCase))
                {
                    if (value.Kind != DateTimeKind.Unspecified)
                        property.CurrentValue = DateTime.SpecifyKind(value, DateTimeKind.Unspecified);
                }
            }
        }
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<ApplicationUser>().HasIndex(x => x.CompanyId);

        b.Entity<Company>().Property(x => x.DefaultFuelConsumption).HasPrecision(10, 2);
        b.Entity<Company>().Property(x => x.DefaultFuelPrice).HasPrecision(12, 2);
        b.Entity<Company>().Property(x => x.DefaultDriverPercent).HasPrecision(5, 2);
        b.Entity<Company>().Property(x => x.DefaultAmortizationPercent).HasPrecision(5, 2);
        b.Entity<Company>().Property(x => x.DefaultDriverTax).HasPrecision(12, 2);

        b.Entity<Client>().HasIndex(x => new { x.CompanyId, x.Name });

        b.Entity<Driver>().HasIndex(x => new { x.CompanyId, x.FullName });
        b.Entity<Driver>().Property(x => x.LicenseExpiry).HasColumnType("timestamp without time zone");
        b.Entity<Driver>().HasOne(x => x.Vehicle).WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<Driver>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.SetNull);

        b.Entity<Vehicle>().HasIndex(x => new { x.CompanyId, x.RegistrationNumber }).IsUnique();
        b.Entity<Vehicle>().Property(x => x.Mileage).HasPrecision(12, 2);

        b.Entity<TransportOrder>().HasIndex(x => new { x.CompanyId, x.Status });
        b.Entity<TransportOrder>().HasIndex(x => new { x.CompanyId, x.LoadingDate });
        b.Entity<TransportOrder>().Property(x => x.Price).HasPrecision(12, 2);
        b.Entity<TransportOrder>().Property(x => x.Distance).HasPrecision(10, 2);
        b.Entity<TransportOrder>().Property(x => x.LoadingDate).HasColumnType("timestamp without time zone");
        b.Entity<TransportOrder>().Property(x => x.DeliveryDate).HasColumnType("timestamp without time zone");
        b.Entity<TransportOrder>().Property(x => x.DeliveredAt).HasColumnType("timestamp without time zone");
        b.Entity<TransportOrder>().HasOne(x => x.Client).WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<TransportOrder>().HasOne(x => x.Driver).WithMany().HasForeignKey(x => x.DriverId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<TransportOrder>().HasOne(x => x.Vehicle).WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.SetNull);

        b.Entity<OrderStatusChange>().HasIndex(x => new { x.CompanyId, x.ChangedAt });
        b.Entity<OrderStatusChange>().Property(x => x.ChangedAt).HasColumnType("timestamp without time zone");
        b.Entity<OrderStatusChange>().HasOne(x => x.Order).WithMany(x => x.StatusHistory).HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);

        b.Entity<MaintenanceRecord>().Property(x => x.Cost).HasPrecision(12, 2);
        b.Entity<MaintenanceRecord>().Property(x => x.Mileage).HasPrecision(12, 2);
        b.Entity<MaintenanceRecord>().Property(x => x.ServiceDate).HasColumnType("timestamp without time zone");
        b.Entity<MaintenanceRecord>().Property(x => x.NextServiceDate).HasColumnType("timestamp without time zone");

        b.Entity<StoredDocument>().Property(x => x.ValidFrom).HasColumnType("timestamp without time zone");
        b.Entity<StoredDocument>().Property(x => x.ValidTo).HasColumnType("timestamp without time zone");
        b.Entity<StoredDocument>().HasIndex(x => new { x.CompanyId, x.ValidTo });
        b.Entity<StoredDocument>().HasOne(x => x.Vehicle).WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<StoredDocument>().HasOne(x => x.Driver).WithMany().HasForeignKey(x => x.DriverId).OnDelete(DeleteBehavior.SetNull);

        b.Entity<TripTask>().Property(x => x.DueDate).HasColumnType("timestamp without time zone");
        b.Entity<TripTask>().Property(x => x.CompletedAt).HasColumnType("timestamp without time zone");
        b.Entity<TripTask>().HasIndex(x => new { x.CompanyId, x.Status });
        b.Entity<TripTask>().HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<TripTask>().HasOne(x => x.Driver).WithMany().HasForeignKey(x => x.DriverId).OnDelete(DeleteBehavior.SetNull);

        b.Entity<TripCalculation>().HasIndex(x => new { x.CompanyId, x.CreatedAt });
        b.Entity<TripCalculation>().HasIndex(x => new { x.CompanyId, x.OrderId });
        foreach (var money in new[]
                 {
                     nameof(TripCalculation.Freight), nameof(TripCalculation.DriverGross), nameof(TripCalculation.DriverNet),
                     nameof(TripCalculation.Fuel), nameof(TripCalculation.Amortization), nameof(TripCalculation.TotalExpenses),
                     nameof(TripCalculation.NetProfit), nameof(TripCalculation.ProfitAfterReserve), nameof(TripCalculation.LogisticSalary),
                     nameof(TripCalculation.DriverTax), nameof(TripCalculation.TollRoads), nameof(TripCalculation.LoadingUnloading),
                     nameof(TripCalculation.DocumentsCustoms), nameof(TripCalculation.Downtime), nameof(TripCalculation.OtherExpenses)
                 })
            b.Entity<TripCalculation>().Property(money).HasPrecision(14, 2);
        foreach (var percent in new[] { nameof(TripCalculation.AmortizationPercent), nameof(TripCalculation.DriverPercent), nameof(TripCalculation.ProfitabilityPercent) })
            b.Entity<TripCalculation>().Property(percent).HasPrecision(7, 2);
        foreach (var km in new[] { nameof(TripCalculation.Distance), nameof(TripCalculation.DeliveryDistance), nameof(TripCalculation.RatePerKm), nameof(TripCalculation.ProfitPerKm), nameof(TripCalculation.MinimumRatePerKm) })
            b.Entity<TripCalculation>().Property(km).HasPrecision(12, 2);
        b.Entity<TripCalculation>().HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<TripCalculation>().HasOne(x => x.Client).WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<TripCalculation>().HasOne(x => x.Driver).WithMany().HasForeignKey(x => x.DriverId).OnDelete(DeleteBehavior.SetNull);
    }
}
