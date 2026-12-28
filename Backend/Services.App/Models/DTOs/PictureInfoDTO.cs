namespace LetsShop.Services.App.Models.DTOs;

/// <summary>What the page of a product takes as pictures, so that it can refuse one before the upload.</summary>
public class PictureInfoDTO
{
    /// <summary>The size of one file.</summary>
    public required int MaxUploadBytes { get; init; }

    /// <summary>For one product.</summary>
    public required int MaxPictures { get; init; }
}
