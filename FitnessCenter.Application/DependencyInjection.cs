using FitnessCenter.Application.Patterns;
using FitnessCenter.Application.Repositories;
using FitnessCenter.Application.Services;
using FitnessCenter.Domain.Entities;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;

namespace FitnessCenter.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddFitnessCenterApplication(this IServiceCollection services)
    {
        services.AddMemoryCache();

        // Part 3 (Singleton via DI)
        services.AddSingleton<IFitnessLogger, CenterLogger>();
        services.AddSingleton<InMemoryNotificationLogStore>();
        services.AddSingleton<INotificationLogStore>(sp => sp.GetRequiredService<InMemoryNotificationLogStore>());

        // Part 4 (Generic Repository with generic constraint)
        services.AddSingleton<IRepository<Member>, InMemoryRepository<Member>>();
        services.AddSingleton<IRepository<Trainer>, InMemoryRepository<Trainer>>();
        services.AddSingleton<IRepository<FitnessClass>, InMemoryRepository<FitnessClass>>();
        services.AddSingleton<IRepository<Booking>, InMemoryRepository<Booking>>();
        services.AddSingleton<IRepository<Payment>, InMemoryRepository<Payment>>();

        // Part 3 (Strategy)
        services.AddSingleton<IPricingStrategy, DurationDiscountPricingStrategy>();
        services.AddSingleton<IPricingService, PricingService>();

        // Part 3 (Factory Method)
        services.AddSingleton<MembershipPlanFactory, BasicPlanFactory>();
        services.AddSingleton<MembershipPlanFactory, StandardPlanFactory>();
        services.AddSingleton<MembershipPlanFactory, VipPlanFactory>();
        services.AddSingleton<IPlanFactoryResolver, PlanFactoryResolver>();

        // Part 3 (Observer)
        services.AddSingleton<IClassNotificationObserver, EmailNotificationObserver>();
        services.AddSingleton<IClassNotificationObserver, SmsNotificationObserver>();
        services.AddSingleton<IClassNotificationObserver, PushNotificationObserver>();
        services.AddSingleton<IClassNotificationSubject, ClassNotificationPublisher>();

        // Part 4 (Decorator Pattern for caching class queries)
        services.AddSingleton<FitnessClassService>();
        services.AddSingleton<IFitnessClassService>(sp =>
            new CachedFitnessClassService(
                sp.GetRequiredService<FitnessClassService>(),
                sp.GetRequiredService<IMemoryCache>(),
                sp.GetRequiredService<IFitnessLogger>()));

        // Part 5 (Business Services)
        services.AddSingleton<IMemberService, MemberService>();
        services.AddSingleton<IBookingService, BookingService>();

        return services;
    }
}
