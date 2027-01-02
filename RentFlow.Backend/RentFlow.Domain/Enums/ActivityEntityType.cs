using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Domain.Enums
{
    // <summary>What an activity is about. A sale is a contract too.</summary>
    public enum ActivityEntityType { User, Property, Listing, Request, Contract, Transaction, Refund }
}
