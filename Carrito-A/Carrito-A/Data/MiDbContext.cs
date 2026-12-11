using Carrito_A.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Carrito_A.Data
{
    public class MiDbContext : IdentityDbContext<Persona, IdentityRole<int>, int>
    {
        public MiDbContext(DbContextOptions<MiDbContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // =====================================
            // IDENTITY
            // =====================================

            modelBuilder.Entity<Persona>()
                .ToTable("Personas");

            modelBuilder.Entity<IdentityRole<int>>()
                .ToTable("Roles");

            modelBuilder.Entity<IdentityUserRole<int>>()
                .ToTable("PersonasRoles");

            // =====================================
            // PRECISION DE IMPORTES
            // =====================================

            modelBuilder.Entity<Producto>()
                .Property(p => p.PrecioVigente)
                .HasPrecision(18, 2);

            modelBuilder.Entity<CarritoItem>()
                .Property(ci => ci.ValorUnitario)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Compra>()
                .Property(c => c.Total)
                .HasPrecision(18, 2);

            // =====================================
            // CARRITOITEM
            // =====================================

            // clave compuesta: CarritoItem es la entidad intermedia entre Carrito y Producto
            // la clave son las dos FK juntas (CarritoId + ProductoId), sin Id propio
            // como la clave no se puede repetir, el mismo producto no aparece dos veces en el mismo carrito
            // (si quieren mas unidades se modifica la cantidad)
            modelBuilder.Entity<CarritoItem>()
                .HasKey(ci => new
                {
                    ci.CarritoId,
                    ci.ProductoId
                });

            // Carrito 1 a N CarritoItems
            modelBuilder.Entity<CarritoItem>()
                .HasOne(ci => ci.Carrito)
                .WithMany(c => c.CarritoItems)
                .HasForeignKey(ci => ci.CarritoId);

            // Producto 1 a N CarritoItems
            modelBuilder.Entity<CarritoItem>()
                .HasOne(ci => ci.Producto)
                .WithMany(p => p.CarritoItems)
                .HasForeignKey(ci => ci.ProductoId);

            // =====================================
            // STOCKITEM
            // =====================================
            // Clave primaria compuesta:
            // Un producto solo puede tener un registro de stock
            // por cada sucursal.

            modelBuilder.Entity<StockItem>()
                .HasKey(si => new
                {
                    si.SucursalId,
                    si.ProductoId
                });

            // Sucursal 1 a N StockItems
            modelBuilder.Entity<StockItem>()
                .HasOne(si => si.Sucursal)
                .WithMany(s => s.StockItems)
                .HasForeignKey(si => si.SucursalId);

            // Producto 1 a N StockItems
            modelBuilder.Entity<StockItem>()
                .HasOne(si => si.Producto)
                .WithMany(p => p.StockItems)
                .HasForeignKey(si => si.ProductoId);

            // =====================================
            // CLIENTE - CARRITO
            // =====================================

            modelBuilder.Entity<Carrito>()
                .HasOne(c => c.Cliente)
                .WithMany(c => c.Carritos)
                .HasForeignKey(c => c.ClienteId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================================
            // CLIENTE - COMPRA
            // =====================================

            modelBuilder.Entity<Compra>()
                .HasOne(c => c.Cliente)
                .WithMany(c => c.Compras)
                .HasForeignKey(c => c.ClienteId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================================
            // CARRITO - COMPRA
            // =====================================

            modelBuilder.Entity<Compra>()
                .HasOne(c => c.Carrito)
                .WithOne(c => c.Compra)
                .HasForeignKey<Compra>(c => c.CarritoId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================================
            // SUCURSAL - COMPRA
            // =====================================

            modelBuilder.Entity<Compra>()
                .HasOne(c => c.Sucursal)
                .WithMany(s => s.Compras)
                .HasForeignKey(c => c.SucursalId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================================
            // RESTRICCIONES DE UNICIDAD
            // =====================================

            modelBuilder.Entity<Persona>()
                .HasIndex(p => p.DNI)
                .IsUnique();

            modelBuilder.Entity<Producto>()
                .HasIndex(p => p.Nombre)
                .IsUnique();

            modelBuilder.Entity<Categoria>()
                .HasIndex(c => c.Nombre)
                .IsUnique();

            modelBuilder.Entity<Marca>()
                .HasIndex(m => m.Nombre)
                .IsUnique();

            modelBuilder.Entity<Sucursal>()
                .HasIndex(s => s.Nombre)
                .IsUnique();

            // Evita legajos repetidos entre empleados.
            modelBuilder.Entity<Empleado>()
                .HasIndex(e => e.Legajo)
                .IsUnique();

            // Evita CUIT/CUIL repetidos entre clientes.
            modelBuilder.Entity<Cliente>()
                .HasIndex(c => c.IdentificacionUnica)
                .IsUnique();

        }

        // =====================================
        // TABLAS DEL SISTEMA
        // =====================================

        public DbSet<Persona> Personas { get; set; }

        public DbSet<Empleado> Empleados { get; set; }

        public DbSet<Cliente> Clientes { get; set; }

        public DbSet<Producto> Productos { get; set; }

        public DbSet<Carrito> Carritos { get; set; }

        public DbSet<CarritoItem> CarritoItems { get; set; }

        public DbSet<Sucursal> Sucursales { get; set; }

        public DbSet<StockItem> StockItems { get; set; }

        public DbSet<Categoria> Categorias { get; set; }

        public DbSet<Compra> Compras { get; set; }

        public DbSet<Marca> Marcas { get; set; }
    }
}