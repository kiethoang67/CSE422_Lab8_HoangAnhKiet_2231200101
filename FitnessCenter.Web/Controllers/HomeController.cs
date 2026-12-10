using System.Diagnostics;
using FitnessCenter.Application.Patterns;
using FitnessCenter.Application.Services;
using FitnessCenter.Domain.Entities;
using FitnessCenter.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace FitnessCenter.Web.Controllers;

public class HomeController : Controller
{
    private readonly IMemberService _memberService;
    private readonly IFitnessClassService _classService;
    private readonly IBookingService _bookingService;
    private readonly IFitnessLogger _logger;
    private readonly INotificationLogStore _notificationStore;

    public HomeController(
        IMemberService memberService,
        IFitnessClassService classService,
        IBookingService bookingService,
        IFitnessLogger logger,
        INotificationLogStore notificationStore)
    {
        _memberService = memberService;
        _classService = classService;
        _bookingService = bookingService;
        _logger = logger;
        _notificationStore = notificationStore;
    }

    public IActionResult Index()
    {
        var vm = new DashboardViewModel
        {
            TotalMembers = _memberService.GetAll().Count,
            TotalClasses = _classService.GetAll().Count,
            ActiveBookings = _bookingService.GetAll().Count(b => b.Status == BookingStatus.Confirmed),
            LoggerInstanceId = _logger.InstanceId,
            RecentNotifications = _notificationStore.GetRecentNotifications().Take(10).ToList(),
            RecentLogs = _logger.GetLogs().Take(10).ToList()
        };

        return View(vm);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
