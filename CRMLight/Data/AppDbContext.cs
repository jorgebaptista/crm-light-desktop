using CRMLight.Models;
using Microsoft.EntityFrameworkCore;

namespace CRMLight.Data
{
    internal partial class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        public DbSet<Socio> Socios { get; set; }
        public DbSet<Cliente> Customers { get; set; }
        public DbSet<Evento> Eventos { get; set; }
        public DbSet<EventoSocio> EventoSocios { get; set; }
        public DbSet<EventoCliente> EventoClientes { get; set; }
        public DbSet<BalancoEvento> BalancoEventos { get; set; }
        public DbSet<BalancoAnual> BalancoAnuais { get; set; }
    }
}