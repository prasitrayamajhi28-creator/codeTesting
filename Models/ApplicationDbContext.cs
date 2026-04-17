using Microsoft.EntityFrameworkCore;

namespace testingCode.Models
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // DbSet example
        public DbSet<Customer> tbl_customer { get; set; }
        public DbSet<Product> tbl_product { get; set; }
        public DbSet<Category> tbl_Category { get; set; }
        public DbSet<Admin> tbl_admin {  get; set; }
        public DbSet<Order> tbl_order {  get; set; }
        public DbSet<Cart> tbl_cart {  get; set; }
        public DbSet<OrderItem> tbl_orderitem { get; set; }
        public DbSet<Review> tbl_review { get; set; }

        public DbSet<Wishlist> tbl_wishlist { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Product>()
                .HasOne(p => p.category)
                .WithMany(c => c.product)
                .HasForeignKey(p => p.cat_id);


            modelBuilder.Entity<Review>()
      .HasOne(r => r.product)
      .WithMany()
      .HasForeignKey(r => r.product_id)
      .HasConstraintName("FK_tbl_review_product");

            // Tell EF that Review.cust_id → tbl_customer.cust_id
            modelBuilder.Entity<Review>()
                .HasOne(r => r.customer)
                .WithMany()
                .HasForeignKey(r => r.cust_id)
                .HasConstraintName("FK_tbl_review_customer");
        }
    }
}
