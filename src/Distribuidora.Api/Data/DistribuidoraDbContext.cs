using Distribuidora.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace Distribuidora.Api.Data;

public sealed class DistribuidoraDbContext(DbContextOptions<DistribuidoraDbContext> options) : DbContext(options)
{
    public DbSet<ProductGroup> ProductGroups => Set<ProductGroup>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<UserAccount> Users => Set<UserAccount>();
    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
    public DbSet<RoutePlan> RoutePlans => Set<RoutePlan>();
    public DbSet<RoutePlanItem> RoutePlanItems => Set<RoutePlanItem>();
    public DbSet<OrderGeneral> OrderGenerals => Set<OrderGeneral>();
    public DbSet<Visit> Visits => Set<Visit>();
    public DbSet<CustomerOrder> Orders => Set<CustomerOrder>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OrderInstallment> OrderInstallments => Set<OrderInstallment>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleItem> SaleItems => Set<SaleItem>();
    public DbSet<Receivable> Receivables => Set<Receivable>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProductGroup>(entity =>
        {
            entity.ToTable("product_groups");
            entity.HasKey(group => group.Id);
            entity.Property(group => group.Name).HasMaxLength(80).IsRequired();
            entity.HasIndex(group => group.Name).IsUnique();
            entity.Property(group => group.Active).HasDefaultValue(true);
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("products");
            entity.HasKey(product => product.Id);
            entity.Property(product => product.Code).HasMaxLength(40).IsRequired();
            entity.HasIndex(product => product.Code).IsUnique();
            entity.Property(product => product.Name).HasMaxLength(120).IsRequired();
            entity.Property(product => product.Description).HasMaxLength(500);
            entity.Property(product => product.Unit).HasMaxLength(24).IsRequired();
            entity.Property(product => product.Price).HasPrecision(12, 2);
            entity.Property(product => product.AvailableStock).IsRequired();
            entity.Property(product => product.ExpirationDate).HasColumnType("date");
            entity.HasIndex(product => product.ExpirationDate);
            entity.Property(product => product.Active).HasDefaultValue(true);
            entity.HasOne(product => product.Group)
                .WithMany(group => group.Products)
                .HasForeignKey(product => product.GroupId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.ToTable("customers");
            entity.HasKey(customer => customer.Id);
            entity.Property(customer => customer.LegalName).HasMaxLength(160).IsRequired();
            entity.Property(customer => customer.TradeName).HasMaxLength(160);
            entity.Property(customer => customer.TaxId).HasMaxLength(20);
            entity.HasIndex(customer => customer.TaxId).IsUnique();
            entity.Property(customer => customer.Phone).HasMaxLength(30);
            entity.Property(customer => customer.Email).HasMaxLength(180);
            entity.Property(customer => customer.Street).HasMaxLength(140);
            entity.Property(customer => customer.Number).HasMaxLength(20);
            entity.Property(customer => customer.Neighborhood).HasMaxLength(80);
            entity.Property(customer => customer.PostalCode).HasMaxLength(12);
            entity.Property(customer => customer.City).HasMaxLength(100);
            entity.Property(customer => customer.State).HasMaxLength(2);
            entity.Property(customer => customer.Active).HasDefaultValue(true);
            entity.Property(customer => customer.VisitCode).IsRequired();
            entity.Property(customer => customer.VisitOrder).IsRequired();
            entity.HasIndex(customer => new { customer.SellerId, customer.VisitCode }).IsUnique();
            entity.HasIndex(customer => new { customer.SellerId, customer.VisitOrder }).IsUnique();
            entity.HasOne(customer => customer.Seller).WithMany().HasForeignKey(customer => customer.SellerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<UserAccount>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(user => user.Id);
            entity.Property(user => user.Name).HasMaxLength(120).IsRequired();
            entity.Property(user => user.Login).HasMaxLength(180).IsRequired();
            entity.HasIndex(user => user.Login).IsUnique();
            entity.Property(user => user.PasswordHash).HasMaxLength(500).IsRequired();
            entity.Property(user => user.Role).HasMaxLength(20).IsRequired();
        });

        modelBuilder.Entity<PaymentMethod>(entity =>
        {
            entity.ToTable("payment_methods");
            entity.HasKey(method => method.Id);
            entity.Property(method => method.Name).HasMaxLength(30).IsRequired();
            entity.HasIndex(method => method.Name).IsUnique();
            entity.Property(method => method.Active).HasDefaultValue(true);
        });

        modelBuilder.Entity<RoutePlan>(entity =>
        {
            entity.ToTable("route_plans");
            entity.HasKey(plan => plan.Id);
            entity.HasIndex(plan => new { plan.SellerId, plan.EffectiveAtUtc }).IsUnique();
            entity.HasOne(plan => plan.Seller).WithMany().HasForeignKey(plan => plan.SellerId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RoutePlanItem>(entity =>
        {
            entity.ToTable("route_plan_items");
            entity.HasKey(item => item.Id);
            entity.HasIndex(item => new { item.RoutePlanId, item.CustomerId }).IsUnique();
            entity.HasIndex(item => new { item.RoutePlanId, item.VisitCode }).IsUnique();
            entity.HasIndex(item => new { item.RoutePlanId, item.VisitOrder }).IsUnique();
            entity.HasOne(item => item.RoutePlan).WithMany(plan => plan.Items).HasForeignKey(item => item.RoutePlanId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(item => item.Customer).WithMany().HasForeignKey(item => item.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderGeneral>(entity =>
        {
            entity.ToTable("order_generals");
            entity.HasKey(batch => batch.Id);
            entity.HasIndex(batch => batch.SendId).IsUnique();
            entity.Property(batch => batch.PayloadHash).HasMaxLength(64).IsRequired();
            entity.Property(batch => batch.Status).HasMaxLength(30).IsRequired();
            entity.Property(batch => batch.CutReviewed).HasDefaultValue(false);
            entity.Property(batch => batch.CancellationReason).HasMaxLength(500);
            entity.HasOne<UserAccount>().WithMany().HasForeignKey(batch => batch.SellerId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Visit>(entity =>
        {
            entity.ToTable("visits");
            entity.HasKey(visit => visit.Id);
            entity.HasIndex(visit => new { visit.OrderGeneralId, visit.CustomerId }).IsUnique();
            entity.HasIndex(visit => new { visit.OrderGeneralId, visit.VisitOrderSnapshot }).IsUnique();
            entity.Property(visit => visit.Status).HasMaxLength(30).IsRequired();
            entity.Property(visit => visit.SkipReason).HasMaxLength(60);
            entity.Property(visit => visit.Note).HasMaxLength(500);
            entity.HasOne(visit => visit.OrderGeneral).WithMany(batch => batch.Visits).HasForeignKey(visit => visit.OrderGeneralId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(visit => visit.Customer).WithMany().HasForeignKey(visit => visit.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CustomerOrder>(entity =>
        {
            entity.ToTable("orders");
            entity.HasKey(order => order.Id);
            entity.HasIndex(order => new { order.OrderGeneralId, order.CustomerId }).IsUnique();
            entity.HasIndex(order => order.VisitId).IsUnique();
            entity.Property(order => order.PaymentCondition).HasMaxLength(20).IsRequired();
            entity.Property(order => order.Status).HasMaxLength(30).IsRequired();
            entity.Property(order => order.ExpectedTotal).HasPrecision(12, 2);
            entity.Property(order => order.FinalTotal).HasPrecision(12, 2);
            entity.HasOne(order => order.OrderGeneral).WithMany(batch => batch.Orders).HasForeignKey(order => order.OrderGeneralId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(order => order.Customer).WithMany().HasForeignKey(order => order.CustomerId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(order => order.Visit).WithOne().HasForeignKey<CustomerOrder>(order => order.VisitId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.ToTable("order_items");
            entity.HasKey(item => item.Id);
            entity.HasIndex(item => new { item.CustomerOrderId, item.ProductId }).IsUnique();
            entity.Property(item => item.ProductNameSnapshot).HasMaxLength(120).IsRequired();
            entity.Property(item => item.UnitPriceSnapshot).HasPrecision(12, 2);
            entity.HasOne(item => item.Order).WithMany(order => order.Items).HasForeignKey(item => item.CustomerOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(item => item.Product).WithMany().HasForeignKey(item => item.ProductId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderInstallment>(entity =>
        {
            entity.ToTable("order_installments");
            entity.HasKey(item => item.Id);
            entity.HasIndex(item => new { item.CustomerOrderId, item.Number }).IsUnique();
            entity.Property(item => item.ExpectedValue).HasPrecision(12, 2);
            entity.HasOne(item => item.Order).WithMany(order => order.Installments).HasForeignKey(item => item.CustomerOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(item => item.PaymentMethod).WithMany().HasForeignKey(item => item.PaymentMethodId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Sale>(entity =>
        {
            entity.ToTable("sales");
            entity.HasKey(sale => sale.Id);
            entity.HasIndex(sale => sale.CustomerOrderId).IsUnique();
            entity.Property(sale => sale.FinalTotal).HasPrecision(12, 2);
            entity.HasOne(sale => sale.Order).WithOne(order => order.Sale).HasForeignKey<Sale>(sale => sale.CustomerOrderId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SaleItem>(entity =>
        {
            entity.ToTable("sale_items");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.UnitPrice).HasPrecision(12, 2);
            entity.HasOne(item => item.Sale).WithMany(sale => sale.Items).HasForeignKey(item => item.SaleId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(item => item.Product).WithMany().HasForeignKey(item => item.ProductId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Receivable>(entity =>
        {
            entity.ToTable("receivables");
            entity.HasKey(receivable => receivable.Id);
            entity.HasIndex(receivable => new { receivable.SaleId, receivable.Number }).IsUnique();
            entity.HasIndex(receivable => receivable.OrderInstallmentId).IsUnique();
            entity.Property(receivable => receivable.DueDate).HasColumnType("date");
            entity.Property(receivable => receivable.ReceivedDate).HasColumnType("date");
            entity.Property(receivable => receivable.BaseValue).HasPrecision(12, 2);
            entity.Property(receivable => receivable.Fine).HasPrecision(12, 2);
            entity.Property(receivable => receivable.Interest).HasPrecision(12, 2);
            entity.Property(receivable => receivable.EarlyDiscount).HasPrecision(12, 2);
            entity.Property(receivable => receivable.ReceivedValue).HasPrecision(12, 2);
            entity.Property(receivable => receivable.Status).HasMaxLength(20).IsRequired();
            entity.HasOne(receivable => receivable.Sale).WithMany(sale => sale.Receivables).HasForeignKey(receivable => receivable.SaleId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(receivable => receivable.PaymentMethod).WithMany().HasForeignKey(receivable => receivable.PaymentMethodId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(receivable => receivable.OrderInstallment).WithMany().HasForeignKey(receivable => receivable.OrderInstallmentId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
