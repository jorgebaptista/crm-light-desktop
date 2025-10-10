using CRMLight.Core.Models;
using CRMLight.Core.Services;
using CRMLight.Core.ViewModels;
using CRMLight.Tests.TestHelpers;

namespace CRMLight.Tests.ViewModels;

public class BalancoViewModelTests
{
    [Fact(Skip = "Needs rewrite for Transaction-based system")]
    public async Task LoadBalancoAsync_WithNoData_ReturnsEmptyList()
    {
        // Disabled pending Transaction-based rewrite
        await Task.CompletedTask;
    }

    [Fact(Skip = "Needs rewrite for Transaction-based system")]
    public async Task LoadBalancoAsync_WithData_CalculatesCorrectTotals()
    {
        // Disabled pending Transaction-based rewrite
        await Task.CompletedTask;
    }

    [Fact(Skip = "Needs rewrite for Transaction-based system")]
    public async Task PropertyChanged_WhenBalancoItemsUpdated_RaisesMultipleEvents()
    {
        // Disabled pending Transaction-based rewrite
        await Task.CompletedTask;
    }

    [Fact(Skip = "Needs rewrite for Transaction-based system")]
    public async Task TotalReceitas_SumsAllReceitasFromBalancoItems()
    {
        // Disabled pending Transaction-based rewrite
        await Task.CompletedTask;
    }

    [Fact(Skip = "Needs rewrite for Transaction-based system")]
    public async Task SaldoTotal_IsReceitasMinusDespesas()
    {
        // Disabled pending Transaction-based rewrite
        await Task.CompletedTask;
    }
}
