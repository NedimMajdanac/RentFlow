using RentFlow.Domain.Common;
using RentFlow.Domain.Entities.Finance;
using RentFlow.Domain.Entities.Identity;
using RentFlow.Domain.Enums;

namespace RentFlow.Domain.Entities.Identity;

/// <summary>The personal settings of one user. A user without a row uses the defaults.</summary>
public class UserSettingsEntity : BaseEntity
{
    public int UserId { get; set; }
    public UserEntity User { get; set; } = null!;

    /// <summary>The currency the forms preselect; null means the base currency.</summary>
    public int? PreferredCurrencyId { get; set; }
    public CurrencyEntity? PreferredCurrency { get; set; }

    public ListViewMode ListView { get; set; } = ListViewMode.Cards;
}