namespace LetsShop.Common.Settings;

/// <summary>What the shop takes as pictures of a product. The pages show these numbers, and the upload checks them.</summary>
public static class PictureLimits
{
    /// <summary>10 MB for one picture.</summary>
    public const int MaxUploadBytes = 10 * 1024 * 1024;

    /// <summary>How many pictures a product can have.</summary>
    public const int MaxPictures = 8;
}
