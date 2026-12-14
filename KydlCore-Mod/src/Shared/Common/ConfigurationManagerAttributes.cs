// ConfigurationManagerAttributes.cs - SHARED (KydlCore 1.2.0, D-104)

using System;
using BepInEx.Configuration;

namespace KydlCore.Common;

/// <summary>
///     SHARED (KydlCore 1.2.0, D-104). Tag for a config entry's description: the BepInEx configuration manager (F1)
///     reads every tag of a class with exactly this name, field by field (so the field names must not change), and
///     KydlCore's hub / KyNetwork read IsAdminOnly. Unset fields (null) keep the manager's default. Usage: <c>
///         new ConfigDescription(text, range, new ConfigurationManagerAttributes { Order = 10 })
///     </c>
///     .
/// </summary>
public struct ConfigurationManagerAttributes : IEquatable<ConfigurationManagerAttributes>
{
    /// <summary>False hides the entry from the manager and from the KY hub.</summary>
    public bool? Browsable;

    /// <summary>Category name shown instead of the section name.</summary>
    public string Category;

    /// <summary>
    ///     Draws the setting's value instead of the manager's default control (e.g. the colour drawer with a hex box,
    ///     rule 12).
    /// </summary>
    public Action<ConfigEntryBase> CustomDrawer;

    /// <summary>The value the reset button sets.</summary>
    public object DefaultValue;

    /// <summary>Description shown instead of the ConfigDescription text.</summary>
    public string Description;

    /// <summary>Name shown instead of the key.</summary>
    public string DispName;

    /// <summary>True hides the reset button.</summary>
    public bool? HideDefaultButton;

    /// <summary>True hides the setting's name (the drawer takes the whole width).</summary>
    public bool? HideSettingName;

    /// <summary>
    ///     True: only an admin (or the host) may change it; the server's value is used (KyNetwork.ShareAdminOnly, KY
    ///     hub lock).
    /// </summary>
    public bool? IsAdminOnly;

    /// <summary>True: shown only when the manager's "advanced" switch is on.</summary>
    public bool? IsAdvanced;

    /// <summary>Value to text for the manager's text box.</summary>
    public Func<object, string> ObjToStr;

    /// <summary>
    ///     Position inside its category: a higher number is shown higher (ConfigOrder.First / Last, rule 36).
    /// </summary>
    public int? Order;

    /// <summary>True: shown but not editable.</summary>
    public bool? ReadOnly;

    /// <summary>Show a number range as a percentage.</summary>
    public bool? ShowRangeAsPercent;

    /// <summary>Text to value for the manager's text box.</summary>
    public Func<string, object> StrToObj;

    /// <summary>Value equality (S3898).</summary>
    bool IEquatable<ConfigurationManagerAttributes>.Equals(ConfigurationManagerAttributes other)
        => object.Equals(Browsable, other.Browsable)
           && object.Equals(Category, other.Category)
           && object.Equals(CustomDrawer, other.CustomDrawer)
           && object.Equals(DefaultValue, other.DefaultValue)
           && object.Equals(Description, other.Description)
           && object.Equals(DispName, other.DispName)
           && object.Equals(HideDefaultButton, other.HideDefaultButton)
           && object.Equals(HideSettingName, other.HideSettingName)
           && object.Equals(IsAdminOnly, other.IsAdminOnly)
           && object.Equals(IsAdvanced, other.IsAdvanced)
           && object.Equals(ObjToStr, other.ObjToStr)
           && object.Equals(Order, other.Order)
           && object.Equals(ReadOnly, other.ReadOnly)
           && object.Equals(ShowRangeAsPercent, other.ShowRangeAsPercent)
           && object.Equals(StrToObj, other.StrToObj);

    /// <inheritdoc />
    public override bool Equals(object obj)
        => obj is ConfigurationManagerAttributes other && ((IEquatable<ConfigurationManagerAttributes>)this).Equals(other);

    /// <inheritdoc />
    public override int GetHashCode()
        => unchecked((((((((((((((((17 * 397) ^ (Browsable?.GetHashCode() ?? 0) * 397) ^
           (Category?.GetHashCode() ?? 0) * 397) ^ (CustomDrawer?.GetHashCode() ?? 0) * 397) ^
           (DefaultValue?.GetHashCode() ?? 0) * 397) ^ (Description?.GetHashCode() ?? 0) * 397) ^
           (DispName?.GetHashCode() ?? 0) * 397) ^ (HideDefaultButton?.GetHashCode() ?? 0) * 397) ^
           (HideSettingName?.GetHashCode() ?? 0) * 397) ^ (IsAdminOnly?.GetHashCode() ?? 0) * 397) ^
           (IsAdvanced?.GetHashCode() ?? 0) * 397) ^ (ObjToStr?.GetHashCode() ?? 0) * 397) ^
           (Order?.GetHashCode() ?? 0) * 397) ^ (ReadOnly?.GetHashCode() ?? 0) * 397) ^
           (ShowRangeAsPercent?.GetHashCode() ?? 0) * 397) ^ (StrToObj?.GetHashCode() ?? 0));
}
