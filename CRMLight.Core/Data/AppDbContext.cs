using CRMLight.Core.Interfaces;
using CRMLight.Core.Models;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace CRMLight.Core.Data
{
    public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        // New unified model (replacing Socios + Clientes)
        public DbSet<Person> Persons { get; set; }
        public DbSet<EventoPerson> EventoPersons { get; set; }

        // Legacy tables (will be dropped after successful migration)
        public DbSet<Socio> Socios { get; set; }
        public DbSet<Cliente> Clientes { get; set; }
        public DbSet<EventoSocio> EventoSocios { get; set; }
        public DbSet<EventoCliente> EventoClientes { get; set; }

        // Other entities
        public DbSet<Evento> Eventos { get; set; }
        public DbSet<EventoTipo> EventoTipos { get; set; }
        public DbSet<EventoLancamento> EventoLancamentos { get; set; }
        public DbSet<EquipmentItem> EquipmentItems { get; set; }
        public DbSet<EquipmentSale> EquipmentSales { get; set; }
        public DbSet<EquipmentStockEntry> EquipmentStockEntries { get; set; }
        public DbSet<Receipt> Receipts { get; set; }
        public DbSet<ReceiptAudit> ReceiptAudits { get; set; }
        public DbSet<Transaction> Transactions { get; set; }
        public DbSet<TransactionAttachment> TransactionAttachments { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // ==================== Soft Delete Query Filters ====================
            // Apply soft delete filter to all ISoftDeletable entities
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                if (typeof(ISoftDeletable).IsAssignableFrom(entityType.ClrType))
                {
                    var parameter = Expression.Parameter(entityType.ClrType, "e");
                    var property = Expression.Property(parameter, nameof(ISoftDeletable.DeletedAt));
                    var filter = Expression.Lambda(
                        Expression.Equal(property, Expression.Constant(null, typeof(DateTime?))),
                        parameter
                    );
                    modelBuilder.Entity(entityType.ClrType).HasQueryFilter(filter);
                }
            }

            // ==================== Entity Configurations ====================
            
            // ==================== NEW: Person & EventoPerson Configuration ====================
            
            // Configure Person entity
            modelBuilder.Entity<Person>()
                .HasIndex(p => p.Status);

            modelBuilder.Entity<Person>()
                .HasIndex(p => p.Email);

            modelBuilder.Entity<Person>()
                .HasIndex(p => p.NIF);

            // Configure EventoPerson many-to-many relationship
            // Unique constraint: one person can only be added to an event once
            modelBuilder.Entity<EventoPerson>()
                .HasIndex(ep => new { ep.EventoId, ep.PersonId })
                .IsUnique();

            modelBuilder.Entity<EventoPerson>()
                .HasOne(ep => ep.Evento)
                .WithMany()
                .HasForeignKey(ep => ep.EventoId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<EventoPerson>()
                .HasOne(ep => ep.Person)
                .WithMany()
                .HasForeignKey(ep => ep.PersonId)
                .OnDelete(DeleteBehavior.Cascade);

            // ==================== LEGACY: Socio/Cliente Configuration ====================
            
            // Configure many-to-many relationship for Evento-Socio
            // Unique constraint only for non-voided records (allows re-adding after void)
            modelBuilder.Entity<EventoSocio>()
                .HasIndex(es => new { es.EventoId, es.SocioId })
                .IsUnique()
                .HasFilter("[IsVoided] = 0");

            modelBuilder.Entity<EventoSocio>()
                .HasOne(es => es.Evento)
                .WithMany(e => e.EventoSocios)
                .HasForeignKey(es => es.EventoId);

            modelBuilder.Entity<EventoSocio>()
                .HasOne(es => es.Socio)
                .WithMany()
                .HasForeignKey(es => es.SocioId);

            // Configure many-to-many relationship for Evento-Cliente
            // Unique constraint only for non-voided records (allows re-adding after void)
            modelBuilder.Entity<EventoCliente>()
                .HasIndex(ec => new { ec.EventoId, ec.ClienteId })
                .IsUnique()
                .HasFilter("[IsVoided] = 0");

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

            // Equipment relations
            modelBuilder.Entity<EquipmentSale>()
                .HasOne(s => s.Item)
                .WithMany()
                .HasForeignKey(s => s.ItemId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure EquipmentSale <-> Transaction bidirectional relationship
            // Transaction already has EquipmentSaleId pointing to EquipmentSale
            // We configure EquipmentSale.Transaction to use that same FK without creating a new one
            modelBuilder.Entity<EquipmentSale>()
                .HasOne(s => s.Transaction)
                .WithOne()
                .HasForeignKey<EquipmentSale>(s => s.TransactionId)
                .OnDelete(DeleteBehavior.SetNull);

            // Receipt relations
            
            // NEW: Receipt <-> Person relationship
            modelBuilder.Entity<Receipt>()
                .HasOne(r => r.Person)
                .WithMany()
                .HasForeignKey(r => r.PersonId)
                .OnDelete(DeleteBehavior.Cascade);

            // LEGACY: Keep old relationship for migration period
            modelBuilder.Entity<Receipt>()
                .HasOne(r => r.Socio)
                .WithMany()
                .HasForeignKey(r => r.SocioId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ReceiptAudit>()
                .HasOne(a => a.Receipt)
                .WithMany()
                .HasForeignKey(a => a.ReceiptId)
                .OnDelete(DeleteBehavior.Cascade);

            // NEW: EquipmentSale <-> Person relationship
            modelBuilder.Entity<EquipmentSale>()
                .HasOne(s => s.Person)
                .WithMany()
                .HasForeignKey(s => s.PersonId)
                .OnDelete(DeleteBehavior.NoAction);

            // LEGACY: Keep old relationships for migration period
            modelBuilder.Entity<EquipmentSale>()
                .HasOne(s => s.Socio)
                .WithMany()
                .HasForeignKey(s => s.SocioId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<EquipmentSale>()
                .HasOne(s => s.Cliente)
                .WithMany()
                .HasForeignKey(s => s.ClienteId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<EquipmentSale>()
                .HasOne(s => s.Evento)
                .WithMany()
                .HasForeignKey(s => s.EventoId)
                .OnDelete(DeleteBehavior.SetNull);

            // Configure EquipmentSale <-> Receipt relationship
            modelBuilder.Entity<EquipmentSale>()
                .HasOne(s => s.Receipt)
                .WithMany()
                .HasForeignKey(s => s.ReceiptId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<EquipmentStockEntry>()
                .HasOne(e => e.Item)
                .WithMany()
                .HasForeignKey(e => e.ItemId)
                .OnDelete(DeleteBehavior.Cascade);

            // Transaction relations
            modelBuilder.Entity<Transaction>()
                .HasOne(t => t.Receipt)
                .WithMany()
                .HasForeignKey(t => t.ReceiptId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Transaction>()
                .HasOne(t => t.EventoLancamento)
                .WithMany()
                .HasForeignKey(t => t.EventoLancamentoId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Transaction>()
                .HasOne(t => t.EquipmentSale)
                .WithMany()
                .HasForeignKey(t => t.EquipmentSaleId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Transaction>()
                .HasOne(t => t.Evento)
                .WithMany()
                .HasForeignKey(t => t.EventoId)
                .OnDelete(DeleteBehavior.SetNull);

            // NEW: Transaction <-> Person relationship
            modelBuilder.Entity<Transaction>()
                .HasOne(t => t.Person)
                .WithMany()
                .HasForeignKey(t => t.PersonId)
                .OnDelete(DeleteBehavior.SetNull);

            // LEGACY: Keep old relationships for migration period
            modelBuilder.Entity<Transaction>()
                .HasOne(t => t.Socio)
                .WithMany()
                .HasForeignKey(t => t.SocioId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Transaction>()
                .HasOne(t => t.Cliente)
                .WithMany()
                .HasForeignKey(t => t.ClienteId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<TransactionAttachment>()
                .HasOne(a => a.Transaction)
                .WithMany(t => t.Attachments)
                .HasForeignKey(a => a.TransactionId)
                .OnDelete(DeleteBehavior.Cascade);

            // Indexes for Transaction queries (common filters)
            modelBuilder.Entity<Transaction>()
                .HasIndex(t => t.TransactionDate);

            modelBuilder.Entity<Transaction>()
                .HasIndex(t => t.Type);

            modelBuilder.Entity<Transaction>()
                .HasIndex(t => new { t.TransactionDate, t.Type });
        }
    }
}
