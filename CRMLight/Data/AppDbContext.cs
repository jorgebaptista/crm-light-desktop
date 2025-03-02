using CRMLight.Models;
using Microsoft.EntityFrameworkCore;

namespace CRMLight.Data
{
    public partial class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        public DbSet<Socio> Socios { get; set; }
        public DbSet<Cliente> Customers { get; set; }
        public DbSet<Evento> Eventos { get; set; }
        public DbSet<EventoSocio> EventoSocios { get; set; }
        public DbSet<EventoCliente> EventoClientes { get; set; }
        public DbSet<BalancoEvento> BalancoEventos { get; set; }
        public DbSet<BalancoAnual> BalancoAnuais { get; set; }

        public void EnsureDatabaseCreated()
        {
            Database.Migrate();
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Define indexes
            modelBuilder.Entity<Socio>()
                .HasIndex(s => s.Email)
                .HasDatabaseName("idx_socio_email");

            modelBuilder.Entity<Cliente>()
                .HasIndex(c => c.Email)
                .HasDatabaseName("idx_cliente_email");

            modelBuilder.Entity<Evento>()
                .HasIndex(e => e.DataEvento)
                .HasDatabaseName("idx_evento_data");

            // Define composite keys
            modelBuilder.Entity<EventoSocio>()
                .HasKey(e => new { e.EventoId, e.SocioId });

            modelBuilder.Entity<EventoCliente>()
                .HasKey(e => new { e.EventoId, e.ClienteId });

            // Define computed columns
            modelBuilder.Entity<BalancoAnual>()
                .Property(b => b.SaldoTotal)
                .HasComputedColumnSql("[TotalEntradas] - [TotalDespesas]", stored: true);

            modelBuilder.Entity<BalancoEvento>()
                .Property(b => b.SaldoTotal)
                .HasComputedColumnSql("[Entradas] - [Despesas]", stored: true);
        }
    }
}