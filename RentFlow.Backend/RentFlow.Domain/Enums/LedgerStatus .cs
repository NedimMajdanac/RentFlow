using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Domain.Enums
{
    /// <summary>Payments and refunds both have these three states, so the view shows one status for both.</summary>
    public enum LedgerStatus { Pending, Completed, Failed }
}
