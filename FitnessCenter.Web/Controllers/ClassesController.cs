using FitnessCenter.Application.Services;
using FitnessCenter.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace FitnessCenter.Web.Controllers;

public class ClassesController : Controller
{
    private readonly IFitnessClassService _classService;
    private readonly IBookingService _bookingService;

    public ClassesController(IFitnessClassService classService, IBookingService bookingService)
    {
        _classService = classService;
        _bookingService = bookingService;
    }

    public IActionResult Index(Guid? trainerId, DateTime? date)
    {
        var classes = (trainerId.HasValue || date.HasValue)
            ? _classService.Filter(trainerId, date)
            : _classService.GetAll();

        return View(new ClassListViewModel
        {
            TrainerId = trainerId,
            Date = date,
            Trainers = _classService.GetAllTrainers(),
            Classes = classes
        });
    }

    public IActionResult Create()
    {
        return View(new ClassFormViewModel
        {
            Trainers = _classService.GetAllTrainers()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(ClassFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Trainers = _classService.GetAllTrainers();
            return View(model);
        }

        var result = _classService.Create(model.Title, model.TrainerId, model.StartTime, model.EndTime, model.Capacity);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            model.Trainers = _classService.GetAllTrainers();
            return View(model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Edit(Guid id)
    {
        var fitnessClass = _classService.GetById(id);
        if (fitnessClass is null)
        {
            return NotFound();
        }

        return View(new ClassFormViewModel
        {
            Id = fitnessClass.Id,
            Title = fitnessClass.Title,
            TrainerId = fitnessClass.TrainerId,
            StartTime = fitnessClass.Schedule.StartTime,
            EndTime = fitnessClass.Schedule.EndTime,
            Capacity = fitnessClass.Capacity,
            Trainers = _classService.GetAllTrainers()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(Guid id, ClassFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Trainers = _classService.GetAllTrainers();
            return View(model);
        }

        var result = _classService.Update(id, model.Title, model.TrainerId, model.StartTime, model.EndTime, model.Capacity);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            model.Trainers = _classService.GetAllTrainers();
            return View(model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Cancel(Guid id, string? reason)
    {
        var result = _bookingService.CancelClass(id, reason ?? "Schedule adjustment");
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(Guid id)
    {
        var result = _classService.Delete(id);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
}
