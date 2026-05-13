using LoginTest.Models;
using Microsoft.EntityFrameworkCore;

namespace LoginTest.Database
{
    public class ApplicationDbContext :DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<UserRole> UserRoles { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Unique constraints
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Username)
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<Role>()
                .HasIndex(r => r.RoleName)
                .IsUnique();

            // Seed default roles
            modelBuilder.Entity<Role>().HasData(
                new Role { Id = 1, RoleName = "Admin", Description = "Full system access" },
                new Role { Id = 2, RoleName = "User", Description = "Regular user access" },
                new Role { Id = 3, RoleName = "Viewer", Description = "Read-only access" }
            );

            // Seed default admin user (password: Admin@123)
            // string hashedPassword = BCrypt.Net.BCrypt.HashPassword("Admin@123");
            const string hashedPassword = "$2a$11$pDZoDlDx3K5QvMDObQlDnOhPM6W7Z/X5eKsOZ6l5T0JjYkqF3Z5fK";
            modelBuilder.Entity<User>().HasData(
                new User
                {
                    Id = 1,
                    Username = "admin",
                    Email = "admin@example.com",
                    PasswordHash = hashedPassword,
                    FirstName = "System",
                    LastName = "Administrator",
                    IsActive = true,
                    CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)  
                }
            );

            // Assign admin role
            modelBuilder.Entity<UserRole>().HasData(
                new UserRole { Id = 1, UserId = 1, RoleId = 1 }
            );
        }
    
}
}
