using CRMLight.Core.Models;
using CRMLight.Core.Services;
using CRMLight.Core.Utils;

namespace CRMLight.Services;

/// <summary>
/// Service for calculating receipt due date previews based on quota type and dates
/// </summary>
public class ReceiptDueDateCalculator
{
    /// <summary>
    /// Calculates the new due date preview for a socio based on receipt parameters
    /// </summary>
    /// <param name="currentDueDate">The socio's current due date (if any)</param>
    /// <param name="quotaType">The quota type for the receipt</param>
    /// <param name="startDate">The start date (issue date) for the receipt</param>
    /// <param name="rollbackFirst">Whether to rollback the current due date first (for edit mode)</param>
    /// <returns>The calculated new due date, or null if calculation fails</returns>
    public static DateTime? CalculateNewDueDate(
        DateTime? currentDueDate,
        TipoQuota quotaType,
        DateTime startDate,
        bool rollbackFirst = false)
    {
        try
        {
            var workingDueDate = currentDueDate;

            // Rollback if in edit mode
            if (rollbackFirst && workingDueDate.HasValue)
            {
                var tempSocio = new Socio
                {
                    DataVencimentoQuotas = workingDueDate,
                    TipoQuota = quotaType
                };
                workingDueDate = SocioService.RollbackQuotaPeriod(tempSocio);
            }

            // Determine base date for calculation
            var baseDate = (workingDueDate.HasValue && workingDueDate.Value.Date > startDate)
                ? workingDueDate.Value
                : startDate;

            return DateUtils.CalculateQuotaDueDate(baseDate, quotaType);
        }
        catch
        {
            return null;
        }
    }
}
