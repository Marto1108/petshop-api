using Microsoft.EntityFrameworkCore;
using Petshop_api.Entity;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;    

namespace Petshop_api.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Category> Categories { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configuración de índices únicos
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<Category>()
                .HasIndex(c => c.Name)
                .IsUnique();

            var roleConverter = new EnumToStringConverter<Role>();
            modelBuilder.Entity<User>()
                .Property(u => u.Role)
                .HasConversion(roleConverter)
                .HasMaxLength(20);

            // Seed data inicial
            SeedData(modelBuilder);
        }

        private static void SeedData(ModelBuilder modelBuilder)
        {
            // Categorías iniciales
            modelBuilder.Entity<Category>().HasData(
                new Category { Id = 1, Name = "Alimentos", Description = "Alimentos para mascotas", IsActive = true },
                new Category { Id = 2, Name = "Juguetes", Description = "Juguetes y entretenimiento", IsActive = true },
                new Category { Id = 3, Name = "Accesorios", Description = "Collares, correas y accesorios", IsActive = true },
                new Category { Id = 4, Name = "Higiene", Description = "Productos de higiene y cuidado", IsActive = true }
            );

            const string AdminPasswordHash = "$2a$11$ACUgW3y3hboAzBEKzSjr/eF4ubNOspEGdd240RnTU2sLXBGaXmhp.";

            modelBuilder.Entity<User>().HasData(
                new User
                {
                    Id = 1,
                    Name = "Administrador",
                    Email = "admin@petshop.com",
                    PasswordHash = AdminPasswordHash, 
                    Role = Role.Vendedor,              
                    IsActive = true
                }
            );
        }

        public override int SaveChanges()
        {
            return base.SaveChanges();
        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            return base.SaveChangesAsync(cancellationToken);
        }
    }
}