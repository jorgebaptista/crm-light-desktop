using System;

namespace CRMLight.Core.Services;

/// <summary>
/// Aggregated financial metrics for a single equipment item.
/// Calculated from stock entries and sales to power dashboards and balances.
/// </summary>
public record EquipmentFinancialSnapshot
{
    public int ItemId { get; init; }
    public int TotalStockAdded { get; init; }
    public int StockAdjustmentDelta { get; init; }
    public int TotalSold { get; init; }
    public int TotalRevenueCents { get; init; }
    public int TotalStockCostCents { get; init; }

    /// <summary>
    /// Units currently available (purchases + adjustments - sold).
    /// </summary>
    public int StockOnHand => TotalStockAdded + StockAdjustmentDelta - TotalSold;

    /// <summary>
    /// Net financial impact (revenue - stock purchases).
    /// </summary>
    public int NetCents => TotalRevenueCents - TotalStockCostCents;

    /// <summary>
    /// Average unit cost for purchased stock (in cents).
    /// </summary>
    public int? AverageUnitCostCents => TotalStockAdded > 0
        ? (int)Math.Round((double)TotalStockCostCents / TotalStockAdded, MidpointRounding.AwayFromZero)
        : null;

    public static EquipmentFinancialSnapshot Empty(int itemId = 0) => new()
    {
        ItemId = itemId
    };
}
