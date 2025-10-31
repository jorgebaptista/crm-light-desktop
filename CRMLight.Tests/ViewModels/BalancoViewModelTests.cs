using CRMLight.Core.Models;
using CRMLight.Core.Services;
using CRMLight.Core.ViewModels;
using CRMLight.Tests.TestHelpers;

namespace CRMLight.Tests.ViewModels;

public class BalancoViewModelTests
{
    [Fact]
    public async Task LoadBalancoAsync_WithNoData_ReturnsEmptyList()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        try
        {
            var vm = new BalancoViewModel(new BalancoService(new TransactionService(db), db));
            await vm.LoadBalancoAsync(DateTime.Today.Year);
            Assert.Empty(vm.BalancoItems);
            Assert.Equal(0, vm.TotalReceitas);
            Assert.Equal(0, vm.TotalDespesas);
            Assert.Equal(0, vm.SaldoTotal);
        }
        finally { conn.Dispose(); db.Dispose(); }
    }

    [Fact]
    public async Task LoadBalancoAsync_WithData_CalculatesCorrectTotals()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        try
        {
            var year = DateTime.Today.Year;
            db.Transactions.AddRange(
                new Transaction { TransactionDate = new DateTime(year, 1, 1), Type = TransactionType.EventIncome, Description = "A", IncomeCents = 1000 },
                new Transaction { TransactionDate = new DateTime(year, 1, 2), Type = TransactionType.EventExpense, Description = "B", ExpenseCents = 300 },
                new Transaction { TransactionDate = new DateTime(year, 1, 3), Type = TransactionType.QuotaPayment, Description = "C", IncomeCents = 200 }
            );
            await db.SaveChangesAsync();

            var vm = new BalancoViewModel(new BalancoService(new TransactionService(db), db));
            await vm.LoadBalancoAsync(year);

            Assert.Equal(1200, vm.TotalReceitas);
            Assert.Equal(300, vm.TotalDespesas);
            Assert.Equal(900, vm.SaldoTotal);
            Assert.Equal(3, vm.BalancoItems.Count);
        }
        finally { conn.Dispose(); db.Dispose(); }
    }

    [Fact]
    public async Task PropertyChanged_WhenBalancoItemsUpdated_RaisesMultipleEvents()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        try
        {
            var year = DateTime.Today.Year;
            db.Transactions.Add(new Transaction { TransactionDate = new DateTime(year, 1, 1), Type = TransactionType.EventIncome, IncomeCents = 100 });
            await db.SaveChangesAsync();

            var vm = new BalancoViewModel(new BalancoService(new TransactionService(db), db));
            var events = new List<string>();
            vm.PropertyChanged += (_, e) => events.Add(e.PropertyName!);

            await vm.LoadBalancoAsync(year);

            Assert.Contains(nameof(BalancoViewModel.BalancoItems), events);
            Assert.Contains(nameof(BalancoViewModel.TotalReceitas), events);
            Assert.Contains(nameof(BalancoViewModel.TotalDespesas), events);
            Assert.Contains(nameof(BalancoViewModel.SaldoTotal), events);
        }
        finally { conn.Dispose(); db.Dispose(); }
    }

    [Fact]
    public async Task TotalReceitas_SumsAllReceitasFromBalancoItems()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        try
        {
            var year = DateTime.Today.Year;
            db.Transactions.AddRange(
                new Transaction { TransactionDate = new DateTime(year, 1, 1), Type = TransactionType.EventIncome, Description = "A", IncomeCents = 100 },
                new Transaction { TransactionDate = new DateTime(year, 1, 2), Type = TransactionType.QuotaPayment, Description = "B", IncomeCents = 50 }
            );
            await db.SaveChangesAsync();

            var vm = new BalancoViewModel(new BalancoService(new TransactionService(db), db));
            await vm.LoadBalancoAsync(year);
            Assert.Equal(150, vm.TotalReceitas);
        }
        finally { conn.Dispose(); db.Dispose(); }
    }

    [Fact]
    public async Task SaldoTotal_IsReceitasMinusDespesas()
    {
        var (db, conn) = TestDbContextFactory.CreateInMemorySqliteDb();
        try
        {
            var year = DateTime.Today.Year;
            db.Transactions.AddRange(
                new Transaction { TransactionDate = new DateTime(year, 1, 1), Type = TransactionType.EventIncome, Description = "A", IncomeCents = 100 },
                new Transaction { TransactionDate = new DateTime(year, 1, 2), Type = TransactionType.EventExpense, Description = "B", ExpenseCents = 60 }
            );
            await db.SaveChangesAsync();

            var vm = new BalancoViewModel(new BalancoService(new TransactionService(db), db));
            await vm.LoadBalancoAsync(year);
            Assert.Equal(40, vm.SaldoTotal);
        }
        finally { conn.Dispose(); db.Dispose(); }
    }
}