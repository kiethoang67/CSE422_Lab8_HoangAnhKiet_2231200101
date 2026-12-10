using FitnessCenter.Application.Services;
using FitnessCenter.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace FitnessCenter.Web.Controllers;

public class BookingsController : Controller
{
    private readonly IBookingService _bookingService;
    private readonly IMemberService _memberService;
    private readonly IFitnessClassService _classService;

    public BookingsController(
        IBookingService bookingService,
        IMemberService memberService,
        IFitnessClassService classService)
    {
        _bookingService = bookingService;
        _memberService = memberService;
        _classService = classService;
    }

    public IActionResult Index()
    {
        return View(BuildViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Book(Guid selectedMemberId, Guid selectedClassId)
    {
        if (selectedMemberId == Guid.Empty || selectedClassId == Guid.Empty)
        {
            TempData["ErrorMessage"] = "Please select both a member and a fitness class.";
            return RedirectToAction(nameof(Index));
        }

        var result = _bookingService.BookClass(selectedMemberId, selectedClassId);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Cancel(Guid bookingId)
    {
        var result = _bookingService.CancelBooking(bookingId);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    private BookingIndexViewModel BuildViewModel()
    {
        var members = _memberService.GetAll();
        var classes = _classService.GetAll();
        var memberLookup = members.ToDictionary(m => m.Id);
        var classLookup = classes.ToDictionary(c => c.Id);

        var bookingItems = _bookingService.GetAll().Select(b =>
        {
            memberLookup.TryGetValue(b.MemberId, out var m);
            classLookup.TryGetValue(b.ClassId, out var c);

            return new BookingItemViewModel
            {
                BookingId = b.Id,
                MemberName = m?.FullName ?? "Unknown",
                MemberCode = m?.MemberCode ?? "-",
                ClassTitle = c?.Title ?? "Unknown",
                ClassStart = c?.Schedule.StartTime ?? b.BookedAt,
                Status = b.Status,
                CountsTowardLimit = b.CountsTowardPlanLimit
            };
        }).ToList();

        return new BookingIndexViewModel
        {
            Members = members,
            Classes = classes.Where(c => !c.IsCancelled).ToList(),
            Bookings = bookingItems
        };
    }
}
