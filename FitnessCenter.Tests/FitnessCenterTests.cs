using FitnessCenter.Application;
using FitnessCenter.Application.Patterns;
using FitnessCenter.Application.Repositories;
using FitnessCenter.Application.Services;
using FitnessCenter.Domain.Entities;
using FitnessCenter.Domain.Legacy;
using FitnessCenter.Domain.ValueObjects;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;

namespace FitnessCenter.Tests;

public class FitnessCenterTests
{
    [Theory]
    [InlineData(MembershipTier.Basic, 1, 500_000)]
    [InlineData(MembershipTier.Basic, 3, 1_425_000)]    // 5% discount
    [InlineData(MembershipTier.Standard, 6, 4_320_000)] // 10% discount
    [InlineData(MembershipTier.Vip, 12, 15_300_000)]    // 15% discount (not compounded!)
    public void Part1_RefactoredCalculator_AppliesNonCompoundingDiscounts(
        MembershipTier tier, int months, decimal expectedFee)
    {
        var calculator = new MembershipFeeCalculator();
        var actual = calculator.CalculateTotalFee(tier, months);
        Assert.Equal(expectedFee, actual);
    }

    [Fact]
    public void Part2_RecordAndEvent_ScheduleSlotEqualityAndClassCancelledEventWork()
    {
        var start = new DateTime(2026, 12, 15, 18, 0, 0);
        var end = new DateTime(2026, 12, 15, 19, 0, 0);
        var slot1 = new ScheduleSlot(start, end);
        var slot2 = new ScheduleSlot(start, end);

        Assert.Equal(slot1, slot2);
        Assert.True(slot1.OverlapsWith(new ScheduleSlot(start.AddMinutes(30), end.AddMinutes(30))));

        var fitnessClass = new FitnessClass(Guid.NewGuid(), "HIIT", Guid.NewGuid(), "Coach Tuan", slot1, 10);
        var memberId = Guid.NewGuid();
        fitnessClass.AddParticipant(memberId);

        Domain.Events.ClassCancelledEventArgs? raisedArgs = null;
        fitnessClass.ClassCancelled += (_, args) => raisedArgs = args;

        fitnessClass.Cancel("Trainer unavailable");

        Assert.NotNull(raisedArgs);
        Assert.Equal("HIIT", raisedArgs!.ClassTitle);
        Assert.Contains(memberId, raisedArgs.AffectedMemberIds);
    }

    [Fact]
    public void Part3_Patterns_FactoryStrategyObserverAndSingletonWorkTogether()
    {
        var services = new ServiceCollection();
        services.AddFitnessCenterApplication();
        using var provider = services.BuildServiceProvider();

        // Singleton check
        var logger1 = provider.GetRequiredService<IFitnessLogger>();
        var logger2 = provider.GetRequiredService<IFitnessLogger>();
        Assert.Same(logger1, logger2);
        Assert.Equal(logger1.InstanceId, logger2.InstanceId);

        // Factory Method check
        var resolver = provider.GetRequiredService<IPlanFactoryResolver>();
        var standardPlan = resolver.CreatePlan(MembershipTier.Standard);
        Assert.IsType<StandardPlan>(standardPlan);
        Assert.Equal(16, standardPlan.MaxClassesPerMonth);

        // Strategy check (extensible promotion)
        var pricingService = provider.GetRequiredService<IPricingService>();
        decimal normalFee = pricingService.Calculate(standardPlan, 6);
        decimal promoFee = pricingService.Calculate(standardPlan, 6, new HolidayPromoPricingStrategy(0.10m));
        Assert.Equal(4_320_000m, normalFee);
        Assert.Equal(3_888_000m, promoFee);
    }

    [Fact]
    public void Part4_CachingDecorator_CachesQueriesAndInvalidatesOnWrite()
    {
        var classRepo = new InMemoryRepository<FitnessClass>();
        var trainerRepo = new InMemoryRepository<Trainer>();
        var memberRepo = new InMemoryRepository<Member>();
        var logger = new CenterLogger();
        var logStore = new InMemoryNotificationLogStore();
        var publisher = new ClassNotificationPublisher(new IClassNotificationObserver[]
        {
            new EmailNotificationObserver(logger, logStore)
        });

        var trainer = new Trainer(Guid.NewGuid(), "Coach Vy", "vy@eiu.vn", "0901112222", "Yoga");
        trainerRepo.Add(trainer);

        var inner = new FitnessClassService(classRepo, trainerRepo, memberRepo, publisher, logger);
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var cached = new CachedFitnessClassService(inner, memoryCache, logger);

        var start = DateTime.UtcNow.Date.AddDays(1).AddHours(8);
        cached.Create("Yoga 1", trainer.Id, start, start.AddHours(1), 10);

        var firstRead = cached.GetAll();
        var secondRead = cached.GetAll();
        Assert.Same(firstRead, secondRead); // Served from cache

        cached.Create("Yoga 2", trainer.Id, start.AddHours(2), start.AddHours(3), 10);
        var thirdRead = cached.GetAll();
        Assert.Equal(2, thirdRead.Count); // Cache invalidated on Create
    }

    [Fact]
    public void Part5_BookingService_EnforcesAllBusinessRulesAndExemptsCancelledClass()
    {
        var services = new ServiceCollection();
        services.AddFitnessCenterApplication();
        using var provider = services.BuildServiceProvider();

        var memberService = provider.GetRequiredService<IMemberService>();
        var classService = provider.GetRequiredService<IFitnessClassService>();
        var bookingService = provider.GetRequiredService<IBookingService>();
        var trainerRepo = provider.GetRequiredService<IRepository<Trainer>>();
        var notificationStore = provider.GetRequiredService<INotificationLogStore>();

        var trainer = new Trainer(Guid.NewGuid(), "Coach Nam", "nam@eiu.vn", "0909998888", "Boxing");
        trainerRepo.Add(trainer);

        var memberResult = memberService.Create("MEM100", "Test User", "test@eiu.vn", "0911223344", MembershipTier.Basic, 1);
        Assert.True(memberResult.Success);
        var member = memberResult.Data!;

        var day = DateTime.UtcNow.Date.AddDays(1);
        var c1 = classService.Create("Class 1", trainer.Id, day.AddHours(17), day.AddHours(18), 1).Data!;
        var cOverlap = classService.Create("Class Overlap", trainer.Id, day.AddHours(17).AddMinutes(30), day.AddHours(18).AddMinutes(30), 5).Data!;

        // Book c1 succeeds
        var b1 = bookingService.BookClass(member.Id, c1.Id);
        Assert.True(b1.Success);

        // Overlapping class fails
        var bOverlap = bookingService.BookClass(member.Id, cOverlap.Id);
        Assert.False(bOverlap.Success);
        Assert.Contains("overlap", bOverlap.Message, StringComparison.OrdinalIgnoreCase);

        // Cancel c1 -> notifies via Email, SMS, Push & exempts from plan limit
        var cancelResult = bookingService.CancelClass(c1.Id, "Power outage");
        Assert.True(cancelResult.Success);

        Assert.Equal(0, bookingService.GetMonthlyCountedBookings(member.Id, day.Year, day.Month));
        Assert.Equal(3, notificationStore.GetRecentNotifications().Count); // Email + SMS + Push
    }

    [Fact]
    public void Part5_BookingService_EnforcesCapacityInactiveMembershipAndPlanLimit()
    {
        var services = new ServiceCollection();
        services.AddFitnessCenterApplication();
        using var provider = services.BuildServiceProvider();

        var memberService = provider.GetRequiredService<IMemberService>();
        var classService = provider.GetRequiredService<IFitnessClassService>();
        var bookingService = provider.GetRequiredService<IBookingService>();
        var trainerRepo = provider.GetRequiredService<IRepository<Trainer>>();

        var trainer = new Trainer(Guid.NewGuid(), "Coach Linh", "linh@eiu.vn", "0908887777", "Pilates");
        trainerRepo.Add(trainer);

        var basicMember = memberService.Create("MEM201", "Alice Nguyen", "alice@eiu.vn", "0912345678", MembershipTier.Basic, 1).Data!;
        var otherMember = memberService.Create("MEM202", "Bob Tran", "bob@eiu.vn", "0912345679", MembershipTier.Vip, 1).Data!;

        var day = DateTime.UtcNow.Date.AddDays(2);

        // Rule: Class full
        var fullClass = classService.Create("Small Pilates", trainer.Id, day.AddHours(9), day.AddHours(10), 1).Data!;
        Assert.True(bookingService.BookClass(otherMember.Id, fullClass.Id).Success);
        var fullAttempt = bookingService.BookClass(basicMember.Id, fullClass.Id);
        Assert.False(fullAttempt.Success);
        Assert.Contains("full", fullAttempt.Message, StringComparison.OrdinalIgnoreCase);

        // Rule: Inactive membership (class date beyond 1-month Basic plan end date)
        var farClass = classService.Create("Future Class", trainer.Id, day.AddMonths(3), day.AddMonths(3).AddHours(1), 5).Data!;
        var inactiveAttempt = bookingService.BookClass(basicMember.Id, farClass.Id);
        Assert.False(inactiveAttempt.Success);
        Assert.Contains("active membership", inactiveAttempt.Message, StringComparison.OrdinalIgnoreCase);

        // Rule: Basic plan limit (max 8 classes/month)
        for (int i = 0; i < 8; i++)
        {
            var slotStart = day.AddDays(i % 5).AddHours(11 + (i / 5) * 2);
            var cls = classService.Create($"Basic Slot {i + 1}", trainer.Id, slotStart, slotStart.AddHours(1), 10).Data!;
            Assert.True(bookingService.BookClass(basicMember.Id, cls.Id).Success);
        }
        var ninthClass = classService.Create("Ninth Class", trainer.Id, day.AddDays(6).AddHours(10), day.AddDays(6).AddHours(11), 10).Data!;
        var limitAttempt = bookingService.BookClass(basicMember.Id, ninthClass.Id);
        Assert.False(limitAttempt.Success);
        Assert.Contains("Plan limit reached", limitAttempt.Message, StringComparison.OrdinalIgnoreCase);

        // Search & Filter checks
        Assert.Single(memberService.Search("MEM201"));
        Assert.Single(memberService.Search("Bob"));
        Assert.NotEmpty(classService.Filter(trainer.Id, day));
    }
}
