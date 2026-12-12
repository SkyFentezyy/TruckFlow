using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TruckFlow.Models;

namespace TruckFlow.Data;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseInitializer");

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await db.Database.EnsureCreatedAsync();
                break;
            }
            catch (Exception ex) when (attempt < 15)
            {
                logger.LogWarning("База даних ще не готова (спроба {Attempt}): {Message}", attempt, ex.Message);
                await Task.Delay(TimeSpan.FromSeconds(2));
            }
        }

        await ApplySchemaUpgradesAsync(db, logger);

        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { AppRoles.Admin, AppRoles.Dispatcher, AppRoles.Driver })
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new IdentityRole(role));

        var env = scope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
        Directory.CreateDirectory(Path.Combine(env.ContentRootPath, "App_Data", "uploads"));
    }

    private static async Task ApplySchemaUpgradesAsync(ApplicationDbContext db, ILogger logger)
    {
        var statements = new[]
        {
            """ALTER TABLE "Companies" ADD COLUMN IF NOT EXISTS "DefaultFuelConsumption" numeric(10,2) NOT NULL DEFAULT 36;""",
            """ALTER TABLE "Companies" ADD COLUMN IF NOT EXISTS "DefaultFuelPrice" numeric(12,2) NOT NULL DEFAULT 91;""",
            """ALTER TABLE "Companies" ADD COLUMN IF NOT EXISTS "DefaultDriverPercent" numeric(5,2) NOT NULL DEFAULT 15;""",
            """ALTER TABLE "Companies" ADD COLUMN IF NOT EXISTS "DefaultAmortizationPercent" numeric(5,2) NOT NULL DEFAULT 10;""",
            """ALTER TABLE "Companies" ADD COLUMN IF NOT EXISTS "DefaultDriverTax" numeric(12,2) NOT NULL DEFAULT 400;""",
            """ALTER TABLE "Companies" ADD COLUMN IF NOT EXISTS "Currency" character varying(10) NOT NULL DEFAULT 'грн';""",

            """ALTER TABLE "AspNetUsers" ADD COLUMN IF NOT EXISTS "IsActive" boolean NOT NULL DEFAULT TRUE;""",
            """ALTER TABLE "AspNetUsers" ADD COLUMN IF NOT EXISTS "CreatedAt" timestamp with time zone NOT NULL DEFAULT now();""",
            """DO $$ BEGIN IF EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='AspNetUsers' AND column_name='CreatedAt' AND data_type='timestamp without time zone') THEN ALTER TABLE "AspNetUsers" ALTER COLUMN "CreatedAt" TYPE timestamp with time zone USING "CreatedAt" AT TIME ZONE 'UTC'; END IF; END $$;""",

            """ALTER TABLE "Clients" ADD COLUMN IF NOT EXISTS "ContactPerson" character varying(120) NOT NULL DEFAULT '';""",
            """ALTER TABLE "Clients" ADD COLUMN IF NOT EXISTS "TaxId" character varying(40) NOT NULL DEFAULT '';""",

            """ALTER TABLE "Drivers" ADD COLUMN IF NOT EXISTS "Notes" text NOT NULL DEFAULT '';""",
            """ALTER TABLE "Vehicles" ADD COLUMN IF NOT EXISTS "Notes" text NOT NULL DEFAULT '';""",

            """ALTER TABLE "Orders" ADD COLUMN IF NOT EXISTS "Distance" numeric(10,2) NOT NULL DEFAULT 0;""",
            """ALTER TABLE "Orders" ADD COLUMN IF NOT EXISTS "Notes" text NOT NULL DEFAULT '';""",
            """ALTER TABLE "Orders" ADD COLUMN IF NOT EXISTS "DeliveryDate" timestamp without time zone NULL;""",
            """ALTER TABLE "Orders" ADD COLUMN IF NOT EXISTS "DeliveredAt" timestamp without time zone NULL;""",
            """DO $$ BEGIN IF EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='Orders' AND column_name='DeliveredAt' AND data_type='timestamp with time zone') THEN ALTER TABLE "Orders" ALTER COLUMN "DeliveredAt" TYPE timestamp without time zone USING "DeliveredAt" AT TIME ZONE 'UTC'; END IF; END $$;""",

            """
            CREATE TABLE IF NOT EXISTS "OrderStatusChanges" (
                "Id" uuid NOT NULL PRIMARY KEY,
                "CompanyId" uuid NOT NULL,
                "OrderId" uuid NOT NULL REFERENCES "Orders" ("Id") ON DELETE CASCADE,
                "Status" integer NOT NULL,
                "Note" character varying(300) NOT NULL DEFAULT '',
                "ChangedBy" character varying(160) NOT NULL DEFAULT '',
                "ChangedAt" timestamp without time zone NOT NULL DEFAULT now()
            );
            """,
            """CREATE INDEX IF NOT EXISTS "IX_OrderStatusChanges_CompanyId_ChangedAt" ON "OrderStatusChanges" ("CompanyId", "ChangedAt");""",
            """CREATE INDEX IF NOT EXISTS "IX_OrderStatusChanges_OrderId" ON "OrderStatusChanges" ("OrderId");""",

            """ALTER TABLE "MaintenanceRecords" ADD COLUMN IF NOT EXISTS "Mileage" numeric(12,2) NOT NULL DEFAULT 0;""",
            """ALTER TABLE "MaintenanceRecords" ADD COLUMN IF NOT EXISTS "Notes" text NOT NULL DEFAULT '';""",

            """ALTER TABLE "Documents" ADD COLUMN IF NOT EXISTS "DriverId" uuid NULL;""",
            """ALTER TABLE "Documents" ADD COLUMN IF NOT EXISTS "ContentType" character varying(120) NOT NULL DEFAULT 'application/octet-stream';""",
            """ALTER TABLE "Documents" ADD COLUMN IF NOT EXISTS "Size" bigint NOT NULL DEFAULT 0;""",

            """ALTER TABLE "Tasks" ADD COLUMN IF NOT EXISTS "Priority" integer NOT NULL DEFAULT 1;""",
            """ALTER TABLE "Tasks" ADD COLUMN IF NOT EXISTS "CompletedAt" timestamp without time zone NULL;""",
            """DO $$ BEGIN IF EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='Tasks' AND column_name='CompletedAt' AND data_type='timestamp with time zone') THEN ALTER TABLE "Tasks" ALTER COLUMN "CompletedAt" TYPE timestamp without time zone USING "CompletedAt" AT TIME ZONE 'UTC'; END IF; END $$;""",
            """ALTER TABLE "Tasks" ADD COLUMN IF NOT EXISTS "CreatedAt" timestamp with time zone NOT NULL DEFAULT now();""",
            """DO $$ BEGIN IF EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='Tasks' AND column_name='CreatedAt' AND data_type='timestamp without time zone') THEN ALTER TABLE "Tasks" ALTER COLUMN "CreatedAt" TYPE timestamp with time zone USING "CreatedAt" AT TIME ZONE 'UTC'; END IF; END $$;""",

            """ALTER TABLE "TripCalculations" ADD COLUMN IF NOT EXISTS "OrderId" uuid NULL;""",
            """ALTER TABLE "TripCalculations" ADD COLUMN IF NOT EXISTS "ClientId" uuid NULL;""",
            """ALTER TABLE "TripCalculations" ADD COLUMN IF NOT EXISTS "DriverId" uuid NULL;""",
            """ALTER TABLE "TripCalculations" ADD COLUMN IF NOT EXISTS "DriverName" character varying(160) NOT NULL DEFAULT '';""",
            """ALTER TABLE "TripCalculations" ADD COLUMN IF NOT EXISTS "ProfitAfterReserve" numeric(14,2) NOT NULL DEFAULT 0;"""
        };

        foreach (var sql in statements)
        {
            try
            {
                await db.Database.ExecuteSqlRawAsync(sql);
            }
            catch (Exception ex)
            {
                logger.LogWarning("Schema upgrade skipped: {Message}", ex.Message);
            }
        }
    }
}
