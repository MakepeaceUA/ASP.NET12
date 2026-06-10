using ShoppingCartApi.Models;

namespace ShoppingCartApi.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly List<Product> _products = new()
    {
        new Product { Id = 1, Name = "Ноутбук", Price = 45000.00m },
        new Product { Id = 2, Name = "Смартфон", Price = 25000.00m },
        new Product { Id = 3, Name = "Беспроводные наушники", Price = 3500.00m },
        new Product { Id = 4, Name = "Механическая клавиатура", Price = 1800.00m },
        new Product { Id = 5, Name = "Игровая мышь", Price = 1200.00m }
    };

    public Task<IEnumerable<Product>> GetAllAsync()
    {
        return Task.FromResult<IEnumerable<Product>>(_products);
    }

    public Task<Product?> GetByIdAsync(int id)
    {
        var product = _products.FirstOrDefault(p => p.Id == id);
        return Task.FromResult(product);
    }
}