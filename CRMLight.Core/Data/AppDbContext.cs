using CRMLight.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace CRMLight.Core.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Socio> Socios { get; set; }
        public DbSet<Cliente> Clientes { get; set; }
        public DbSet<Evento> Eventos { get; set; }
        public DbSet<EventoSocio> EventoSocios { get; set; }
        public DbSet<EventoCliente> EventoClientes { get; set; }
        public DbSet<EventoTipo> EventoTipos { get; set; }
        public DbSet<EventoLancamento> EventoLancamentos { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Configure many-to-many relationship for Evento-Socio
            modelBuilder.Entity<EventoSocio>()
                .HasKey(es => new { es.EventoId, es.SocioId });

            modelBuilder.Entity<EventoSocio>()
                .HasOne(es => es.Evento)
                .WithMany(e => e.EventoSocios)
                .HasForeignKey(es => es.EventoId);

            modelBuilder.Entity<EventoSocio>()
                .HasOne(es => es.Socio)
                .WithMany()
                .HasForeignKey(es => es.SocioId);

            // Configure many-to-many relationship for Evento-Cliente
            modelBuilder.Entity<EventoCliente>()
                .HasKey(ec => new { ec.EventoId, ec.ClienteId });

            modelBuilder.Entity<EventoCliente>()
                .HasOne(ec => ec.Evento)
                .WithMany(e => e.EventoClientes)
                .HasForeignKey(ec => ec.EventoId);

            modelBuilder.Entity<EventoCliente>()
                .HasOne(ec => ec.Cliente)
                .WithMany()
                .HasForeignKey(ec => ec.ClienteId);

            // Configure lancamentos relationship
            modelBuilder.Entity<EventoLancamento>()
                .HasOne(l => l.Evento)
                .WithMany()
                .HasForeignKey(l => l.EventoId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
