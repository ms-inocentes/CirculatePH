using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using CirculatePH.Models;

namespace CirculatePH.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<BloodRequest> BloodRequests => Set<BloodRequest>();
    public DbSet<BloodBankCenter> BloodBanks => Set<BloodBankCenter>();
    public DbSet<DonationHistoryItem> DonationHistory => Set<DonationHistoryItem>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Stock levels are saved together with their blood bank.
        builder.Entity<BloodBankCenter>()
             .OwnsMany(b => b.Inventory, ib =>
             {
                 ib.WithOwner().HasForeignKey("BloodBankCenterId");
                 ib.HasKey(i => i.Id);
                 ib.Property(i => i.Id).ValueGeneratedOnAdd();
                 ib.HasIndex("BloodBankCenterId");
             });
    }
}
