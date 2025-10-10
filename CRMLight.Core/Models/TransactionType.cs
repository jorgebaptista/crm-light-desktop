namespace CRMLight.Core.Models;

/// <summary>
/// Categorizes financial transactions for reporting and filtering.
/// </summary>
public enum TransactionType
{
    /// <summary>
    /// Receipt issued to a socio (general income recorded via receipt system).
    /// </summary>
    Receipt,

    /// <summary>
    /// Quota/membership fee payment from a socio.
    /// </summary>
    QuotaPayment,

    /// <summary>
    /// Payment received for event participation (from socio or cliente).
    /// </summary>
    EventPayment,

    /// <summary>
    /// Expense related to an event (e.g., venue, medals, logistics).
    /// </summary>
    EventExpense,

    /// <summary>
    /// Income related to an event (e.g., sponsorship, donations).
    /// </summary>
    EventIncome,

    /// <summary>
    /// Sale of equipment/merchandise to a socio or cliente.
    /// </summary>
    EquipmentSale,

    /// <summary>
    /// Purchase of equipment/merchandise by the club (expense).
    /// </summary>
    EquipmentPurchase,

    /// <summary>
    /// General income not categorized above.
    /// </summary>
    OtherIncome,

    /// <summary>
    /// General expense not categorized above.
    /// </summary>
    OtherExpense
}
