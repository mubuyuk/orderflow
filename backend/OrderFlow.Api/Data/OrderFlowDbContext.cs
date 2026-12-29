using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Api.Domain;

namespace OrderFlow.Api.Data;

/// <summary>
/// The data model for all databases, and the context used for PostgreSQL.
/// <see cref="SqlServerOrderFlowDbContext"/> adds what is specific to SQL Server.
/// </summary>
public class OrderFlowDbContext : IdentityUserContext<IdentityUser>
{
    public OrderFlowDbContext(DbContextOptions<OrderFlowDbContext> options) : base(options)
    {
    }

    protected OrderFlowDbContext(DbContextOptions options) : base(options)
    {
    }

    public DbSet<MenuCategory> MenuCategories => Set<MenuCategory>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<MenuCategory>(category =>
        {
            category.HasIndex(c => c.Slug).IsUnique();
            category.Property(c => c.Slug).HasMaxLength(100);
            category.Property(c => c.Name).HasMaxLength(100);
            category.Property(c => c.Description).HasMaxLength(500);
        });

        builder.Entity<Product>(product =>
        {
            product.HasIndex(p => p.Slug).IsUnique();
            product.Property(p => p.Slug).HasMaxLength(100);
            product.Property(p => p.Name).HasMaxLength(100);
            product.Property(p => p.Description).HasMaxLength(500);
            product.Property(p => p.Price).HasPrecision(10, 2);
            product.HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
            product.ToTable(t => t.HasCheckConstraint("CK_Products_Price", "\"Price\" >= 0"));
        });

        builder.Entity<Order>(order =>
        {
            // Order numbers start at 1001 so that the first orders look like ordinary order numbers.
            // SqlServerOrderFlowDbContext does the same for SQL Server.
            if (Database.IsNpgsql())
            {
                order.Property(o => o.Id).HasIdentityOptions(startValue: 1001);
            }

            order.Property(o => o.CustomerName).HasMaxLength(100);
            order.Property(o => o.PhoneNumber).HasMaxLength(20);
            order.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);
            order.Property(o => o.TotalAmount).HasPrecision(12, 2);
            order.HasIndex(o => new { o.Status, o.CreatedAt });
            order.HasMany(o => o.Items).WithOne().HasForeignKey(i => i.OrderId);
        });

        builder.Entity<OrderItem>(item =>
        {
            item.ToTable("OrderItems", t => t.HasCheckConstraint("CK_OrderItems_Quantity", "\"Quantity\" > 0"));
            item.Property(i => i.ProductName).HasMaxLength(100);
            item.Property(i => i.UnitPrice).HasPrecision(10, 2);
            item.HasOne<Product>().WithMany().HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
