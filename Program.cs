using ShoppingCartApi.Middleware;
using ShoppingCartApi.Repositories;
using ShoppingCartApi.Services;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, configuration) =>
{
    configuration
        .MinimumLevel.Information()
        .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] [{UserId}] {Message:lj}{NewLine}{Exception}")
        .ReadFrom.Configuration(context.Configuration);
});

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(20);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = ".ShoppingCart.Session";
});

builder.Services.AddSingleton<IProductRepository, ProductRepository>();
builder.Services.AddScoped<ICartService, CartService>();

var app = builder.Build();

app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseMiddleware<LogContextMiddleware>();
app.UseSession();


app.MapGet("/api/products", async (IProductRepository repository, ILogger<Program> logger) =>
{
    logger.LogInformation("Запрос каталога товаров");
    var products = await repository.GetAllAsync();
    return Results.Ok(products);
});

app.MapGet("/api/identify", (HttpContext context, ILogger<Program> logger) =>
{
    const string cookieName = "UserId";
    
    if (context.Request.Cookies.TryGetValue(cookieName, out var existingUserId))
    {
        logger.LogInformation("Пользователь идентифицирован по существующей куки");
        return Results.Ok(new { UserId = existingUserId, Status = "Existing" });
    }

    var newUserId = Guid.NewGuid().ToString();
    var cookieOptions = new CookieOptions
    {
        HttpOnly = true,
        Expires = DateTimeOffset.UtcNow.AddDays(7),
        SameSite = SameSiteMode.Strict
    };
    
    context.Response.Cookies.Append(cookieName, newUserId, cookieOptions);
    logger.LogInformation("Создан новый идентификатор пользователя");

    return Results.Ok(new { UserId = newUserId, Status = "Created" });
});

app.MapPost("/api/cart/add/{productId:int}", async (int productId, int? quantity, HttpContext context, ICartService cartService, ILogger<Program> logger) =>
{
    int qty = quantity ?? 1;
    logger.LogInformation("Запрос на добавление {Quantity} шт. товара ID: {ProductId}", qty, productId);
    
    await cartService.AddItemAsync(context.Session, productId, qty);
    
    return Results.Ok(new { Message = "Товар успешно добавлен в корзину" });
});

app.MapGet("/api/cart", async (HttpContext context, ICartService cartService, ILogger<Program> logger) =>
{
    logger.LogInformation("Запрос просмотра корзины");
    var cart = await cartService.GetCartAsync(context.Session);
    return Results.Ok(cart);
});

app.MapPost("/api/cart/clear", async (HttpContext context, ICartService cartService, ILogger<Program> logger) =>
{
    logger.LogInformation("Запрос на очистку корзины");
    await cartService.ClearCartAsync(context.Session);
    return Results.NoContent();
});

try
{
    Log.Information("Запуск Shopping Cart API приложения...");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Критическая ошибка при запуске приложения");
}
finally
{
    Log.Information("Завершение работы Shopping Cart API");
    Log.CloseAndFlush();
}