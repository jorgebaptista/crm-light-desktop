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
    OtherExpense,

    // ============================================================================
    // MANUAL TRANSACTION TYPES (Added for direct balance management)
    // ============================================================================

    /// <summary>
    /// Initial balance / opening balance entry (typically done at year start or system initialization).
    /// Used to set the starting balance when migrating from another system or beginning a new fiscal year.
    /// </summary>
    InitialBalance,

    /// <summary>
    /// Cash deposit into the club's account.
    /// Example: Member deposits cash, bank transfer received, donation.
    /// </summary>
    CashDeposit,

    /// <summary>
    /// Cash withdrawal from the club's account.
    /// Example: ATM withdrawal, cash payment made without receipt.
    /// </summary>
    CashWithdrawal,

    /// <summary>
    /// Bank transfer (incoming or outgoing).
    /// Example: Transfer between accounts, payment via bank transfer.
    /// </summary>
    BankTransfer,

    /// <summary>
    /// Manual correction/adjustment to fix balance discrepancies.
    /// Should require explanation in Notes field for audit purposes.
    /// </summary>
    Correction
}