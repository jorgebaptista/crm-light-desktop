using CRMLight.Core.Interfaces;
using CRMLight.Core.Models;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace CRMLight.Core.Data
{
    public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        // Unified Person model
        public DbSet<Person> Persons { get; set; }

        public DbSet<EventoPerson> EventoPersons { get; set; }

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
        public DbSet<Attachment> Attachments { get; set; }
        public DbSet<OpeningBalance> OpeningBalances { get; set; }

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

            // Configure lancamentos relationship
            modelBuilder.Entity<EventoLancamento>()
                .HasOne(l => l.Evento)
                .WithMany()
                .HasForeignKey(l => l.EventoId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<EventoLancamento>()
                .HasOne(l => l.Receipt)
                .WithMany()
                .HasForeignKey(l => l.ReceiptId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<EventoLancamento>()
                .HasOne(l => l.ReceiptPerson)
                .WithMany()
                .HasForeignKey(l => l.ReceiptPersonId)
                .OnDelete(DeleteBehavior.SetNull);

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
            // CRITICAL: Use SetNull instead of Cascade to preserve receipts when person is deleted
            // This prevents data loss - receipts remain in the system with null PersonId for audit trail
            modelBuilder.Entity<Receipt>()
                .HasOne(r => r.Person)
                .WithMany()
                .HasForeignKey(r => r.PersonId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Receipt>()
                .HasOne(r => r.Attachment)
                .WithOne()
                .HasForeignKey<Receipt>(r => r.AttachmentId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<ReceiptAudit>()
                .HasOne(a => a.Receipt)
                .WithMany()
                .HasForeignKey(a => a.ReceiptId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<EquipmentSale>()
                .HasOne(s => s.Person)
                .WithMany()
                .HasForeignKey(s => s.PersonId)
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

            modelBuilder.Entity<EquipmentStockEntry>()
                .HasOne(e => e.Attachment)
                .WithOne()
                .HasForeignKey<EquipmentStockEntry>(e => e.AttachmentId)
                .OnDelete(DeleteBehavior.SetNull);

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

            modelBuilder.Entity<Transaction>()
                .HasOne(t => t.Person)
                .WithMany()
                .HasForeignKey(t => t.PersonId)
                .OnDelete(DeleteBehavior.SetNull);

            // Attachment relations
            modelBuilder.Entity<Attachment>()
                .HasOne(a => a.Transaction)
                .WithMany(t => t.Attachments)
                .HasForeignKey(a => a.TransactionId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Attachment>()
                .HasOne(a => a.Receipt)
                .WithMany()
                .HasForeignKey(a => a.ReceiptId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Attachment>()
                .HasOne(a => a.StockEntry)
                .WithMany()
                .HasForeignKey(a => a.StockEntryId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Attachment>()
                .HasOne(a => a.Evento)
                .WithMany()
                .HasForeignKey(a => a.EventoId)
                .OnDelete(DeleteBehavior.Cascade);

            // Indexes for Transaction queries (common filters)
            modelBuilder.Entity<Transaction>()
                .HasIndex(t => t.TransactionDate);

            modelBuilder.Entity<Transaction>()
                .HasIndex(t => t.Type);

            modelBuilder.Entity<Transaction>()
                .HasIndex(t => new { t.TransactionDate, t.Type });

            // OpeningBalance: unique index on Year
            modelBuilder.Entity<OpeningBalance>()
                .HasIndex(ob => ob.Year)
                .IsUnique();
        }
    }
}
