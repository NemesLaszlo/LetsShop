namespace LetsShop.Services.Catalog.Services.Pictures;

/// <summary>The pictures of the products.</summary>
public interface IPictureService
{
    /// <summary>Finds a stored picture.</summary>
    /// <param name="id">The picture.</param>
    /// <param name="width">One of the stored widths.</param>
    /// <param name="cancelToken">Stops it.</param>
    /// <returns>Its key in the file store.</returns>
    Task<string> FindFileAsync(Guid id, int width, CancellationToken cancelToken);

    /// <summary>Throws when there is no such product or when it has as many pictures as it can have.</summary>
    Task CheckRoomAsync(Guid productId, CancellationToken cancelToken);

    /// <summary>Adds a picture behind the others.</summary>
    /// <param name="productId">The product.</param>
    /// <param name="content">What somebody sent. It can be anything.</param>
    /// <param name="cancelToken">Stops it.</param>
    Task AddAsync(Guid productId, Stream content, CancellationToken cancelToken);

    /// <summary>Puts the pictures of a product into the given order, which has to name each of them once.</summary>
    Task OrderAsync(Guid productId, IReadOnlyList<Guid> pictureIds, CancellationToken cancelToken);

    /// <returns>The product that had the picture.</returns>
    Task<Guid> DeleteAsync(Guid id, CancellationToken cancelToken);
}
