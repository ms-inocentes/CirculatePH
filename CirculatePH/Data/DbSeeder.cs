using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using CirculatePH.Models;

namespace CirculatePH.Data;

public static class DbSeeder
{
    public static readonly string[] Roles = { "User", "BloodBank", "Admin" };

    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();

        // Creates circulateph.db with all tables on first run. If you change the
        // models later, delete circulateph.db (or switch to migrations).
        await db.Database.EnsureCreatedAsync();

        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in Roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        await SeedAdminAsync(services);
        await SeedSampleBloodBanksAsync(db);
    }

    // The admin account comes from configuration ("SeedAdmin" in appsettings),
    // so no password is hard-coded here.
    private static async Task SeedAdminAsync(IServiceProvider services)
    {
        var config = services.GetRequiredService<IConfiguration>();
        var email = config["SeedAdmin:Email"];
        var password = config["SeedAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return;

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        if (await userManager.FindByEmailAsync(email) != null)
            return;

        var admin = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = "CirculatePH Admin"
        };

        var result = await userManager.CreateAsync(admin, password);
        if (result.Succeeded)
            await userManager.AddToRoleAsync(admin, "Admin");
    }

    // Sample blood banks so donors and requesters have something to see.
    // Stock numbers are made-up demo values and the coordinates are approximate.
    private static async Task SeedSampleBloodBanksAsync(AppDbContext db)
    {
        if (await db.BloodBanks.AnyAsync())
            return;

        db.BloodBanks.AddRange(
            new BloodBankCenter
            {
                Name = "Philippine Red Cross - Port Area", Classification = "Public Blood Bank",
                Address = "Port Area, Manila", Latitude = 14.5866, Longitude = 120.9701, IsVerified = true,
                Inventory = new List<InventoryItem>
                {
                    new InventoryItem { BloodType = "O+", Units = 12 },
                    new InventoryItem { BloodType = "A+", Units = 8 },
                    new InventoryItem { BloodType = "B+", Units = 5 },
                    new InventoryItem { BloodType = "AB+", Units = 7 },
                    new InventoryItem { BloodType = "O-", Units = 2 }
                }
            },
            new BloodBankCenter
            {
                Name = "PGH Blood Bank", Classification = "Hospital",
                Address = "Taft Ave, Manila", Latitude = 14.5776, Longitude = 120.9856, IsVerified = true,
                Inventory = new List<InventoryItem>
                {
                    new InventoryItem { BloodType = "O+", Units = 9 },
                    new InventoryItem { BloodType = "A+", Units = 4 },
                    new InventoryItem { BloodType = "B+", Units = 3 }
                }
            },
            new BloodBankCenter
            {
                Name = "St. Luke's Blood Bank", Classification = "Hospital",
                Address = "E. Rodriguez, Quezon City", Latitude = 14.6180, Longitude = 121.0255, IsVerified = true,
                Inventory = new List<InventoryItem>
                {
                    new InventoryItem { BloodType = "A+", Units = 10 },
                    new InventoryItem { BloodType = "AB+", Units = 6 },
                    new InventoryItem { BloodType = "O-", Units = 1 }
                }
            },
            new BloodBankCenter
            {
                Name = "Philippine Heart Center", Classification = "Hospital",
                Address = "East Ave, Quezon City", Latitude = 14.6445, Longitude = 121.0464, IsVerified = true,
                Inventory = new List<InventoryItem>
                {
                    new InventoryItem { BloodType = "O+", Units = 7 },
                    new InventoryItem { BloodType = "B+", Units = 11 },
                    new InventoryItem { BloodType = "AB-", Units = 3 }
                }
            });

        await db.SaveChangesAsync();
    }
}
