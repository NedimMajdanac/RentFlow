using RentFlow.Domain.Common;
using RentFlow.Domain.Entities.Identity;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Domain.Entities.Finance
{

    /// <summary>
    /// One change of the currency a pending payment is paid in. The history is never edited or deleted:
    /// the payment itself only holds the current conversion, this table holds how it got there.
    /// </summary>
    public class TransactionCurrencyChangeEntity : BaseEntity
    {
        public int TransactionId { get; set; }
        public TransactionEntity Transaction { get; set; } = null!;

        public int ChangedById { get; set; }
        public UserEntity ChangedBy { get; set; } = null!;

        public int PreviousPaidCurrencyId { get; set; }
        public CurrencyEntity PreviousPaidCurrency { get; set; } = null!;
        public decimal PreviousPaidAmount { get; set; }
        public decimal PreviousAppliedRate { get; set; }
        public decimal PreviousPaidRateToBase { get; set; }

        public int NewPaidCurrencyId { get; set; }
        public CurrencyEntity NewPaidCurrency { get; set; } = null!;
        public decimal NewPaidAmount { get; set; }
        public decimal NewAppliedRate { get; set; }
        public decimal NewPaidRateToBase { get; set; }

        public string? Note { get; set; }
    }
}
