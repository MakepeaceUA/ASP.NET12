using ShoppingCartApi.Dtos;

namespace ShoppingCartApi.Services;

public interface ICartService
{
    Task AddItemAsync(ISession session, int productId, int quantity);
    Task<CartDto> GetCartAsync(ISession session);
    Task ClearCartAsync(ISession session);
}