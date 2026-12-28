using CommonLibraries;
using LetsShop.Common.Models.DTOs;
using LetsShop.Services.Orders.Models.Orders.DTOs;

namespace LetsShop.Services.Orders.Services.Orders;

/// <summary>The orders of a customer. One of somebody else is not found.</summary>
public interface IOrderService
{
    /// <summary>One page of them, newest first.</summary>
    Task<PaginationDTO<OrderDTO>> ListAsync(Guid accountId, QueryPageDTO page, CancellationToken cancelToken);

    Task<OrderDTO> GetAsync(Guid accountId, Guid orderId, CancellationToken cancelToken);
}
