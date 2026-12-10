using FitnessCenter.Application;
using FitnessCenter.Application.Patterns;
using FitnessCenter.Application.Repositories;
using FitnessCenter.Application.Services;
using FitnessCenter.Domain.Entities;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddFitnessCenterApplication();

var app = builder.Build();

// Seed initial sample data using Part 3 Factory & Strategy and Part 4 Generic Repositories
using (var scope = app.Services.CreateScope())
{
    var sp = scope.ServiceProvider;
    SeedDataService.Seed(
        sp.GetRequiredService<IRepository<Trainer>>(),
        sp.GetRequiredService<IRepository<Member>>(),
        sp.GetRequiredService<IRepository<FitnessClass>>(),
        sp.GetRequiredService<IPlanFactoryResolver>(),
        sp.GetRequiredService<IPricingService>(),
        sp.GetRequiredService<IRepository<Payment>>());
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
