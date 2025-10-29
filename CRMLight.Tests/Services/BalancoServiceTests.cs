using CRMLight.Core.Models;
using CRMLight.Core.Services;
using CRMLight.Tests.TestHelpers;

namespace CRMLight.Tests.Services;

public class BalancoServiceTests
{
    [Fact]
    public async Task GetBalancoAnualAsync_ReturnsItemsAndCategories()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        try
        {
            var tx = new TransactionService(db);
            var svc = new BalancoService(tx);

            var year = DateTime.Today.Year;

            await tx.CreateTransactionAsync(new Transaction { TransactionDate = new DateTime(year, 1, 10), Type = TransactionType.OtherIncome, Description = "Donation", IncomeCents = 1000, ExpenseCents = 0 });
            await tx.CreateTransactionAsync(new Transaction { TransactionDate = new DateTime(year, 2, 5), Type = TransactionType.OtherIncome, Description = "Sponsorship", IncomeCents = 2000, ExpenseCents = 0 });
            await tx.CreateTransactionAsync(new Transaction { TransactionDate = new DateTime(year, 2, 6), Type = TransactionType.OtherExpense, Description = "Logistics", IncomeCents = 0, ExpenseCents = 500 });

            var items = await svc.GetBalancoAnualAsync(year);
            Assert.Equal(3, items.Count);
            Assert.Equal(3000, items.Sum(i => i.Receitas));
            Assert.Equal(500, items.Sum(i => i.Despesas));
        }
        finally { conn.Dispose(); db.Dispose(); }
    }

    [Fact]
    public async Task GetBalancoAnualAsync_FiltersByYear()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        try
        {
            var tx = new TransactionService(db);
            var svc = new BalancoService(tx);
            var year = 2024;

            await tx.CreateTransactionAsync(new Transaction { TransactionDate = new DateTime(2024, 1, 1), Type = TransactionType.EventIncome, Description = "A", IncomeCents = 100 });
            await tx.CreateTransactionAsync(new Transaction { TransactionDate = new DateTime(2025, 1, 1), Type = TransactionType.EventIncome, Description = "B", IncomeCents = 200 });

            var items = await svc.GetBalancoAnualAsync(year);
            Assert.Single(items);
            Assert.Equal(100, items[0].Receitas);
        }
        finally { conn.Dispose(); db.Dispose(); }
    }

    [Fact]
    public async Task GetBalancoAnualAsync_OrdersByDate()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        try
        {
            var tx = new TransactionService(db);
            var svc = new BalancoService(tx);
            var year = DateTime.Today.Year;

            await tx.CreateTransactionAsync(new Transaction { TransactionDate = new DateTime(year, 1, 1), Type = TransactionType.EventIncome, Description = "A", IncomeCents = 100 });
            await tx.CreateTransactionAsync(new Transaction { TransactionDate = new DateTime(year, 3, 1), Type = TransactionType.EventIncome, Description = "B", IncomeCents = 200 });
            await tx.CreateTransactionAsync(new Transaction { TransactionDate = new DateTime(year, 2, 1), Type = TransactionType.EventIncome, Description = "C", IncomeCents = 300 });

            var items = await svc.GetBalancoAnualAsync(year);
            var dates = items.Select(i => i.DataEvento).ToList();
            Assert.True(dates.SequenceEqual(dates.OrderByDescending(d => d)));
        }
        finally { conn.Dispose(); db.Dispose(); }
    }
}