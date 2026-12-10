using FitnessCenter.Application.Patterns;
using FitnessCenter.Application.Repositories;
using FitnessCenter.Domain.Entities;
using FitnessCenter.Domain.Legacy;
using FitnessCenter.Domain.ValueObjects;

namespace FitnessCenter.Application.Services;

public static class SeedDataService
{
    public static void Seed(
        IRepository<Trainer> trainerRepo,
        IRepository<Member> memberRepo,
        IRepository<FitnessClass> classRepo,
        IPlanFactoryResolver planResolver,
        IPricingService pricingService,
        IRepository<Payment> paymentRepo)
    {
        if (trainerRepo.GetAll().Any())
        {
            return;
        }

        var t1 = new Trainer(Guid.NewGuid(), "Nguyen Minh Tuan", "tuan.nguyen@eiu-fit.vn", "0901234561", "HIIT & Strength", "CPT-101");
        var t2 = new Trainer(Guid.NewGuid(), "Tran Thao Vy", "vy.tran@eiu-fit.vn", "0901234562", "Yoga & Mobility", "RYT-200");
        var t3 = new Trainer(Guid.NewGuid(), "Le Hoang Nam", "nam.le@eiu-fit.vn", "0901234563", "Boxing & Cardio", "BOX-305");
        trainerRepo.Add(t1);
        trainerRepo.Add(t2);
        trainerRepo.Add(t3);

        var today = DateTime.UtcNow.Date;
        var members = new[]
        {
            ("MEM001", "Koang Anh Kiet", "kiet.koang@eiu.edu.vn", "0912345001", MembershipTier.Vip, 12),
            ("MEM002", "Nguyen Lan Anh", "lananh@eiu.edu.vn", "0912345002", MembershipTier.Standard, 6),
            ("MEM003", "Pham Quoc Bao", "bao.pham@eiu.edu.vn", "0912345003", MembershipTier.Basic, 3)
        };

        foreach (var (code, name, email, phone, tier, months) in members)
        {
            var plan = planResolver.CreatePlan(tier);
            var member = new Member(Guid.NewGuid(), code, name, email, phone, plan, today, today.AddMonths(months));
            memberRepo.Add(member);

            var fee = pricingService.Calculate(plan, months);
            var payment = new Payment(Guid.NewGuid(), member.Id, fee, "Card");
            payment.MarkCompleted();
            paymentRepo.Add(payment);
        }

        var classes = new[]
        {
            new FitnessClass(Guid.NewGuid(), "Morning Power Yoga", t2.Id, t2.FullName, new ScheduleSlot(today.AddDays(1).AddHours(7), today.AddDays(1).AddHours(8)), 15),
            new FitnessClass(Guid.NewGuid(), "Evening HIIT Burn", t1.Id, t1.FullName, new ScheduleSlot(today.AddDays(1).AddHours(18), today.AddDays(1).AddHours(19)), 12),
            new FitnessClass(Guid.NewGuid(), "Cardio Boxing", t3.Id, t3.FullName, new ScheduleSlot(today.AddDays(2).AddHours(18), today.AddDays(2).AddHours(19)), 10),
            new FitnessClass(Guid.NewGuid(), "Core & Mobility", t2.Id, t2.FullName, new ScheduleSlot(today.AddDays(2).AddHours(19).AddMinutes(30), today.AddDays(2).AddHours(20).AddMinutes(30)), 14)
        };

        foreach (var fc in classes)
        {
            classRepo.Add(fc);
        }
    }
}
