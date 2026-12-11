using Microsoft.EntityFrameworkCore;
using SmartLibrary.Models;

namespace SmartLibrary.Data
{
    public class LibraryDbContext : DbContext
    {
        public LibraryDbContext(
        DbContextOptions<LibraryDbContext> options)
        : base(options)
        {
        }


    // =========================================================
    // TABLES
    // =========================================================

    public DbSet<Book> Books { get; set; } = null!;

        public DbSet<Author> Authors { get; set; } = null!;

        public DbSet<Category> Categories { get; set; } = null!;

        public DbSet<Issue> Issues { get; set; } = null!;

        public DbSet<LibraryUser> LibraryUsers { get; set; } = null!;

        public DbSet<SavedBook> SavedBooks { get; set; } = null!;

        public DbSet<Notification> Notifications { get; set; } = null!;

        public DbSet<ContactMessage> ContactMessages { get; set; } = null!;

        public DbSet<BorrowRequest> BorrowRequests { get; set; } = null!;

        public DbSet<LibraryMembership> LibraryMemberships { get; set; } = null!;

        public DbSet<DeliveryPerson> DeliveryPeople { get; set; } = null!;

        public DbSet<Delivery> Deliveries { get; set; } = null!;

        public DbSet<DeliveryArea> DeliveryAreas { get; set; } = null!;

        public DbSet<Refund> Refunds { get; set; }

        public DbSet<RenewalRequest> RenewalRequests { get; set; }

        // =========================================================
        // MODEL CONFIGURATION
        // =========================================================

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // =====================================================
            // DELIVERY PERSON - UNIQUE EMAIL
            // =====================================================

            modelBuilder.Entity<DeliveryPerson>()
                .HasIndex(d => d.Email)
                .IsUnique();

            // =====================================================
            // DELIVERY AREA - UNIQUE AREA NAME
            // =====================================================

            modelBuilder.Entity<DeliveryArea>()
                .HasIndex(a => a.AreaName)
                .IsUnique();

            // =====================================================
            // BORROW REQUEST -> DELIVERY AREA
            // =====================================================

            modelBuilder.Entity<BorrowRequest>()
                .HasOne(br => br.DeliveryArea)
                .WithMany()
                .HasForeignKey(br => br.DeliveryAreaId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================================================
            // DELIVERY -> BORROW REQUEST
            // =====================================================

            modelBuilder.Entity<Delivery>()
                .HasOne(d => d.BorrowRequest)
                .WithMany()
                .HasForeignKey(d => d.BorrowRequestId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================================================
            // DELIVERY -> DELIVERY PERSON
            // =====================================================

            modelBuilder.Entity<Delivery>()
                .HasOne(d => d.DeliveryPerson)
                .WithMany()
                .HasForeignKey(d => d.DeliveryPersonId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================================================
            // BOOK -> CATEGORY
            // =====================================================

            modelBuilder.Entity<Book>()
                .HasOne(b => b.Category)
                .WithMany()
                .HasForeignKey(b => b.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================================================
            // BOOK -> AUTHOR
            // =====================================================

            modelBuilder.Entity<Book>()
                .HasOne(b => b.Author)
                .WithMany()
                .HasForeignKey(b => b.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================================================
            // ISSUE -> BOOK
            // =====================================================

            modelBuilder.Entity<Issue>()
                .HasOne(i => i.Book)
                .WithMany()
                .HasForeignKey(i => i.BookId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================================================
            // ISSUE -> LIBRARY USER
            // =====================================================

            modelBuilder.Entity<Issue>()
                .HasOne(i => i.LibraryUser)
                .WithMany()
                .HasForeignKey(i => i.LibraryUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================================================
            // LIBRARY MEMBERSHIP - AMOUNT PRECISION
            // =====================================================

            modelBuilder.Entity<LibraryMembership>()
                .Property(m => m.Amount)
                .HasPrecision(10, 2);

            // =====================================================
            // LIBRARY USER - UNIQUE EMAIL
            // =====================================================

            modelBuilder.Entity<LibraryUser>()
                .HasIndex(u => u.Email)
                .IsUnique();

            // =====================================================
            // LIBRARY USER - UNIQUE USERNAME
            // =====================================================

            modelBuilder.Entity<LibraryUser>()
                .HasIndex(u => u.Username)
                .IsUnique();

            // =====================================================
            // BOOK TITLE
            // =====================================================

            modelBuilder.Entity<Book>()
                .Property(b => b.Title)
                .IsRequired()
                .HasMaxLength(200);

            // =====================================================
            // BOOK ROWVERSION
            // =====================================================

            modelBuilder.Entity<Book>()
                .Property(b => b.RowVersion)
                .IsRowVersion();

            // =====================================================
            // CATEGORY NAME
            // =====================================================

            modelBuilder.Entity<Category>()
                .Property(c => c.CategoryName)
                .IsRequired()
                .HasMaxLength(100);

            // =====================================================
            // AUTHOR NAME
            // =====================================================

            modelBuilder.Entity<Author>()
                .Property(a => a.Name)
                .IsRequired()
                .HasMaxLength(150);
        }
    }


}
