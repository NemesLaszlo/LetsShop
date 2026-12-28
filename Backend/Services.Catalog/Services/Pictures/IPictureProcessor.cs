using LetsShop.Common;

namespace LetsShop.Services.Catalog.Services.Pictures;

/// <summary>
/// Turns a file that somebody sent into the pictures that are stored. Nothing is stored that did not go through here: the result is painted
/// anew, so it holds no place, no camera and nothing that hides in a file.
/// </summary>
public interface IPictureProcessor
{
    /// <param name="content">A JPEG, PNG or WebP file with one picture. Its content decides, not its name. It has to be seekable.</param>
    /// <param name="cancelToken">Stops the work.</param>
    /// <exception cref="CommonLibraries.AppException">
    /// <see cref="ErrorCode.PictureNotAPicture"/>, <see cref="ErrorCode.PictureTooManyPixels"/>, or <see cref="ErrorCode.PictureBusy"/> when
    /// too many others are waiting.
    /// </exception>
    Task<ProcessedPicture> ProcessAsync(Stream content, CancellationToken cancelToken);
}
