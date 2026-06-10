using System.Text.Json;
using ShoppingCartApi.Dtos;
using ShoppingCartApi.Exceptions;
using ShoppingCartApi.Models;
using ShoppingCartApi.Repositories;

namespace ShoppingCartApi.Services;

public class CartService : ICartService
{
    private readonly IProductRepository _productRepository;
    private readonly ILogger<CartService> _logger;
    private const string CartSessionKey = "ShoppingCartData";

    public CartService(IProductRepository productRepository, ILogger<CartService> logger)
    {
        _productRepository = productRepository;
        _logger = logger;
    }

    public async Task AddItemAsync(ISession session, int productId, int quantity)
    {
        _logger.LogInformation("Попытка добавления товара ID: {ProductId}, Количество: {Quantity}", productId, quantity);

        if (quantity <= 0)
        {
            _logger.LogWarning("Передано некорректное количество товара: {Quantity}", quantity);
            throw new ValidationException("quantity", "Количество товара должно быть больше 0.");
        }

        var product = await _productRepository.GetByIdAsync(productId);
        if (product == null)
        {
            _logger.LogWarning("Товар с ID {ProductId} не найден", productId);
            throw new ProductNotFoundException(productId);
        }

        var cart = GetCartFromSession(session);
        var existingItem = cart.FirstOrDefault(i => i.ProductId == productId);

        if (existingItem != null)
        {
            existingItem.Quantity += quantity;
        }
        else
        {
            cart.Add(new CartItem { ProductId = productId, Quantity = quantity });
        }

        SaveCartToSession(session, cart);
        _logger.LogInformation("Товар ID: {ProductId} успешно добавлен в корзину в количестве {Quantity}", productId, quantity);
    }

    public async Task<CartDto> GetCartAsync(ISession session)
    {
        _logger.LogInformation("Запрос на получение содержимого корзины");
        var cartItems = GetCartFromSession(session);
        var cartDto = new CartDto();

        foreach (var item in cartItems)
        {
            var product = await _productRepository.GetByIdAsync(item.ProductId);
            if (product != null)
            {
                cartDto.Items.Add(new CartItemDto
                {
                    ProductId = item.ProductId,
                    ProductName = product.Name,
                    Price = product.Price,
                    Quantity = item.Quantity
                });
            }
        }

        cartDto.TotalPrice = cartDto.Items.Sum(i => i.TotalItemPrice);
        _logger.LogInformation("Корзина сформирована. Позиций: {Count}, Общая стоимость: {TotalPrice}", cartDto.Items.Count, cartDto.TotalPrice);
        return cartDto;
    }

    public Task ClearCartAsync(ISession session)
    {
        _logger.LogInformation("Запрос на очистку корзины");
        session.Remove(CartSessionKey);
        _logger.LogInformation("Корзина успешно очищена");
        return Task.CompletedTask;
    }

    private List<CartItem> GetCartFromSession(ISession session)
    {
        try
        {
            var data = session.GetString(CartSessionKey);
            if (string.IsNullOrEmpty(data))
            {
                return new List<CartItem>();
            }
            return JsonSerializer.Deserialize<List<CartItem>>(data) ?? new List<CartItem>();
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Ошибка десериализации данных корзины из сессии");
            throw new ValidationException("session", "Данные сессии повреждены или имеют некорректный формат.");
        }
    }

    private void SaveCartToSession(ISession session, List<CartItem> cart)
    {
        var data = JsonSerializer.Serialize(cart);
        session.SetString(CartSessionKey, data);
    }
}