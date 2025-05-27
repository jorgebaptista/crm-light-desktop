using CRMLight.Models;
using Microsoft.EntityFrameworkCore;

namespace CRMLight.Data
{
    public partial class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        public DbSet<Socio> Socios { get; set; }
        public DbSet<Cliente> Clientes { get; set; }
        public DbSet<Evento> Eventos { get; set; }
        public DbSet<EventoSocio> EventoSocios { get; set; }
        public DbSet<EventoCliente> EventoClientes { get; set; }
        public DbSet<BalancoEvento> BalancoEventos { get; set; }
        public DbSet<BalancoAnual> BalancoAnuais { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            ConfigureSocio(modelBuilder);
            ConfigureCliente(modelBuilder);
            ConfigureEvento(modelBuilder);
            ConfigureEventoSocio(modelBuilder);
            ConfigureEventoCliente(modelBuilder);
            ConfigureBalancoEvento(modelBuilder);
            ConfigureBalancoAnual(modelBuilder);
        }

        private static void ConfigureSocio(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Socio>()
                .HasIndex(s => s.Email)
                .HasDatabaseName("idx_socio_email");

            modelBuilder.Entity<Socio>()
                .Property(s => s.TipoQuota)
                .HasConversion<int>()
                .HasDefaultValue(TipoQuota.Anual);
        }

        private static void ConfigureCliente(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Cliente>()
                .HasIndex(c => c.Email)
                .HasDatabaseName("idx_cliente_email");
        }

        private static void ConfigureEvento(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Evento>()
                .HasIndex(e => e.DataEvento)
                .HasDatabaseName("idx_evento_data");
        }

        private static void ConfigureEventoSocio(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<EventoSocio>()
                .HasKey(e => new { e.EventoId, e.SocioId });

            modelBuilder.Entity<EventoSocio>()
                .HasOne(es => es.Evento)
                .WithMany(e => e.EventoSocios)
                .HasForeignKey(es => es.EventoId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<EventoSocio>()
                .HasOne(es => es.Socio)
                .WithMany()
                .HasForeignKey(es => es.SocioId)
                .OnDelete(DeleteBehavior.Cascade);
        }

        private static void ConfigureEventoCliente(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<EventoCliente>()
                .HasKey(e => new { e.EventoId, e.ClienteId });

            modelBuilder.Entity<EventoCliente>()
                .HasOne(ec => ec.Evento)
                .WithMany(e => e.EventoClientes)
                .HasForeignKey(ec => ec.EventoId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<EventoCliente>()
                .HasOne(ec => ec.Cliente)
                .WithMany()
                .HasForeignKey(ec => ec.ClienteId)
                .OnDelete(DeleteBehavior.Cascade);
        }

        private static void ConfigureBalancoEvento(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<BalancoEvento>()
                .HasOne(be => be.Evento)
                .WithMany()
                .HasForeignKey(be => be.EventoId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<BalancoEvento>()
                .Property(b => b.SaldoTotal)
                .HasComputedColumnSql("[Entradas] - [Despesas]", stored: true);
        }

        private static void ConfigureBalancoAnual(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<BalancoAnual>()
                .Property(b => b.SaldoTotal)
                .HasComputedColumnSql("[TotalEntradas] - [TotalDespesas]", stored: true);
        }
    }
}

