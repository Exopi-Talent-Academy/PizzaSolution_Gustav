using PizzaPlace;
using PizzaPlace.Factories;
using PizzaPlace.Repositories;
using PizzaPlace.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(o =>
{
    o.AddPolicy("allowAll",
        policy =>
        {
            policy.WithOrigins(
            // "whatEver.homepage.com"
            );
            policy.AllowAnyHeader();
            policy.AllowCredentials();
            policy.AllowAnyMethod();
        });
});

builder.Services.AddControllers();
builder.Services.AddOpenApiDocument(d =>
{
    d.Title = "Pizza Place";
    d.Version = "v1";
});

// Register services:
var services = builder.Services;
services.AddSingleton(TimeProvider.System);

services.AddTransient<IStockRepository>(sp => new StockRepository(sp.GetRequiredService<IConfiguration>()));
services.AddTransient<IRecipeRepository>(sp => new RecipeRepository(sp.GetRequiredService<IConfiguration>()));
services.AddTransient<IOrderRepository>(sp => new OrderRepository(sp.GetRequiredService<IConfiguration>()));

// Register ovens:
services.AddTransient<NormalPizzaOven>();
services.AddTransient<AssemblyLinePizzaOven>();
services.AddTransient<GiantRevolvingPizzaOven>();
services.AddTransient<IPizzaOven, GiantRevolvingPizzaOven>();

services.AddTransient<ISmartOvenDispatcher, SmartOvenDispatcher>();

services.AddTransient<IStockService, StockService>();
services.AddTransient<IRecipeService, RecipeService>();
services.AddTransient<IOrderingService>(sp => new OrderingService(
    sp.GetRequiredService<IStockService>(),
    sp.GetRequiredService<IRecipeService>(),
    sp.GetRequiredService<IMenuService>(),
    sp.GetRequiredService<ISmartOvenDispatcher>(),
    sp.GetRequiredService<IOrderRepository>(),
    sp.GetRequiredService<TimeProvider>()
));
services.AddTransient<IMenuService, MenuService>();
services.AddTransient<IAutoRestockService, AutoRestockService>();
services.AddTransient<IAnalyticsService, AnalyticsService>();
services.AddTransient<ISimulationService>(sp => new SimulationService(
    sp.GetRequiredService<IOrderingService>(),
    sp.GetRequiredService<IStockRepository>(),
    sp.GetRequiredService<IAutoRestockService>(),
    sp.GetRequiredService<IOrderRepository>()
));

var app = builder.Build();

app.UseMiddleware<PizzaPlace.Middlewares.ExceptionHandlingMiddleware>();

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseOpenApi();
app.UseSwaggerUi();

app.UseCors("allowAll");

app.MapControllers();

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<IRecipeRepository>().AddStandardRecipes();
    await scope.ServiceProvider.GetRequiredService<IStockRepository>().AddStandardStocks();
}

app.Run();
