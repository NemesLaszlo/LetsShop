namespace LetsShop.Common.Settings;

/// <summary>The section <c>DemoData</c>.</summary>
public class DemoDataSettings
{
    public const string Section = "DemoData";

    /// <summary>
    /// Fills the shop with invented products, a customer and orders at the start. Only in the environments Development and Demo, because
    /// everybody can read the password of that customer. Default: false.
    /// </summary>
    public bool Enabled { get; set; }
}
