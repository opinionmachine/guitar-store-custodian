using Custodian.EntityFrameworkCore;
using GuitarStore.Model;
using Microsoft.EntityFrameworkCore;

namespace GuitarStore.Data;

public sealed class StoreDb(DbContextOptions<StoreDb> options) : DbContext(options)
{
    public DbSet<Guitar> Guitars => Set<Guitar>();

    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.AddCustodianTables();

        modelBuilder.Entity<Guitar>(guitar =>
        {
            guitar.ToTable("guitars");
            guitar.Property(g => g.Price).HasPrecision(10, 2);
        });

        modelBuilder.Entity<Order>(order =>
        {
            order.ToTable("orders");
            order.Property(o => o.Total).HasPrecision(10, 2);
            order.HasOne<Guitar>().WithMany().HasForeignKey(o => o.GuitarId);
        });
    }
}
