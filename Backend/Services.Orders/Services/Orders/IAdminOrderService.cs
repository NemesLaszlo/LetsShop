using CommonLibraries;
using LetsShop.Services.Orders.Models.Orders.DTOs;

namespace LetsShop.Services.Orders.Services.Orders;

/// <summary>The orders of all customers, for administrators.</summary>
public interface IAdminOrderService
{
    /// <summary>One page of them, newest first.</summary>
    Task<PaginationDTO<AdminOrderDTO>> SearchAsync(QueryAdminOrderDTO query, CancellationToken cancelToken);

    Task<AdminOrderDTO> GetAsync(Guid orderId, CancellationToken cancelToken);
}
