using RentFlow.Application.Modules.Currencies.Common;

namespace RentFlow.Application.Modules.Refunds.Common;

public static class RefundMath
{
    /// <summary>
    /// The effect of a refund on the obligation (an installment, the deposit or the sale price), in the contract currency.
    /// A partial refund undoes a proportional share of the original amount. The refund that uses up the rest of the
    /// payment undoes exactly what is left, so the effects of all refunds of one payment always add up to the original
    /// amount (no cent is lost to rounding).
    /// </summary>
    public static decimal ContractEffect(
        decimal paidAmount, decimal originalAmount,
        decimal alreadyRefundedPaid, decimal alreadyRefundedContract, decimal refundPaid)
    {
        if (paidAmount <= 0) throw new ArgumentOutOfRangeException(nameof(paidAmount), "The paid amount must be positive.");

        var contractLeft = Math.Max(0m, originalAmount - alreadyRefundedContract);

        if (alreadyRefundedPaid + refundPaid >= paidAmount) return contractLeft;

        var proportional = CurrencyRules.RoundAmount(refundPaid * originalAmount / paidAmount);
        return Math.Min(proportional, contractLeft);
    }
}