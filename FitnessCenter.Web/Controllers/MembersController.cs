using FitnessCenter.Application.Services;
using FitnessCenter.Domain.Legacy;
using FitnessCenter.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace FitnessCenter.Web.Controllers;

public class MembersController : Controller
{
    private readonly IMemberService _memberService;
    private readonly IBookingService _bookingService;

    public MembersController(IMemberService memberService, IBookingService bookingService)
    {
        _memberService = memberService;
        _bookingService = bookingService;
    }

    public IActionResult Index(string? search)
    {
        var members = _memberService.Search(search);
        return View(new MemberListViewModel
        {
            SearchQuery = search,
            Members = members
        });
    }

    public IActionResult Create()
    {
        return View(new MemberFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(MemberFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = _memberService.Create(
            model.MemberCode,
            model.FullName,
            model.Email,
            model.PhoneNumber,
            model.Tier,
            model.DurationMonths);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Edit(Guid id)
    {
        var member = _memberService.GetById(id);
        if (member is null)
        {
            return NotFound();
        }

        return View(new MemberFormViewModel
        {
            Id = member.Id,
            MemberCode = member.MemberCode,
            FullName = member.FullName,
            Email = member.Email,
            PhoneNumber = member.PhoneNumber,
            Tier = member.ActivePlan?.Tier ?? MembershipTier.Basic,
            DurationMonths = 1
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(Guid id, MemberFormViewModel model, bool renewPlan = false)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = _memberService.Update(
            id,
            model.FullName,
            model.Email,
            model.PhoneNumber,
            renewPlan ? model.Tier : null,
            renewPlan ? model.DurationMonths : null);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(Guid id)
    {
        var result = _memberService.Delete(id);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
}
