using RentFlow.Domain.Common;
using RentFlow.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Domain.Entities.Identity
{
    /// <summary>One thing a user did. Records are never edited or deleted: they are the history.</summary>
    public class UserActivityEntity : BaseEntity
    {
        public int UserId { get; set; }
        public UserEntity User { get; set; } = null!;

        public ActivityType Type { get; set; }
        public string Description { get; set; } = "";

        /// <summary>The record the activity is about (a contract, a payment...), when there is one.</summary>
        public ActivityEntityType? EntityType { get; set; }
        public int? EntityId { get; set; }

        /// <summary>The person was an administrator when they did it (for example an admin who rejected somebody's request).</summary>
        public bool ActorIsAdmin { get; set; }

        /// <summary>When it happened (UTC). Set by the logger, not by the database defaults.</summary>
        public DateTime OccurredAtUtc { get; set; }
    }
}
