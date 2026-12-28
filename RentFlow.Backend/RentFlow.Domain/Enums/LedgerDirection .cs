using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Domain.Enums
{
    /// <summary>Which way the money moved for the person looking at the view. None in the admin view of all records.</summary>
    public enum LedgerDirection { None, Incoming, Outgoing }
}
