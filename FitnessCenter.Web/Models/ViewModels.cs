using System.ComponentModel.DataAnnotations;
using FitnessCenter.Application.Patterns;
using FitnessCenter.Domain.Entities;
using FitnessCenter.Domain.Legacy;

namespace FitnessCenter.Web.Models;

public sealed class DashboardViewModel
{
    public int TotalMembers { get; set; }
    public int TotalClasses { get; set; }
    public int ActiveBookings { get; set; }
    public Guid LoggerInstanceId { get; set; }
    public IReadOnlyList<NotificationLogEntry> RecentNotifications { get; set; } = Array.Empty<NotificationLogEntry>();
    public IReadOnlyList<string> RecentLogs { get; set; } = Array.Empty<string>();
}

public sealed class MemberListViewModel
{
    public string? SearchQuery { get; set; }
    public IReadOnlyList<Member> Members { get; set; } = Array.Empty<Member>();
}

public sealed class MemberFormViewModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Member code is required.")]
    [StringLength(20, MinimumLength = 3)]
    [Display(Name = "Member Code")]
    public string MemberCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(100, MinimumLength = 2)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Invalid email format.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required.")]
    [StringLength(20, MinimumLength = 8, ErrorMessage = "Phone number must be at least 8 digits.")]
    [Display(Name = "Phone Number")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Membership Plan")]
    public MembershipTier Tier { get; set; } = MembershipTier.Basic;

    [Range(1, 36, ErrorMessage = "Duration must be between 1 and 36 months.")]
    [Display(Name = "Duration (Months)")]
    public int DurationMonths { get; set; } = 3;
}

public sealed class ClassListViewModel
{
    public Guid? TrainerId { get; set; }
    public DateTime? Date { get; set; }
    public IReadOnlyList<Trainer> Trainers { get; set; } = Array.Empty<Trainer>();
    public IReadOnlyList<FitnessClass> Classes { get; set; } = Array.Empty<FitnessClass>();
}

public sealed class ClassFormViewModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Class title is required.")]
    [StringLength(100, MinimumLength = 2)]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Trainer is required.")]
    [Display(Name = "Trainer")]
    public Guid TrainerId { get; set; }

    [Required]
    [Display(Name = "Start Time")]
    public DateTime StartTime { get; set; } = DateTime.Now.Date.AddDays(1).AddHours(18);

    [Required]
    [Display(Name = "End Time")]
    public DateTime EndTime { get; set; } = DateTime.Now.Date.AddDays(1).AddHours(19);

    [Range(1, 100, ErrorMessage = "Capacity must be between 1 and 100.")]
    public int Capacity { get; set; } = 15;

    public IReadOnlyList<Trainer> Trainers { get; set; } = Array.Empty<Trainer>();
}

public sealed class BookingIndexViewModel
{
    [Required]
    [Display(Name = "Member")]
    public Guid SelectedMemberId { get; set; }

    [Required]
    [Display(Name = "Fitness Class")]
    public Guid SelectedClassId { get; set; }

    public IReadOnlyList<Member> Members { get; set; } = Array.Empty<Member>();
    public IReadOnlyList<FitnessClass> Classes { get; set; } = Array.Empty<FitnessClass>();
    public IReadOnlyList<BookingItemViewModel> Bookings { get; set; } = Array.Empty<BookingItemViewModel>();
}

public sealed class BookingItemViewModel
{
    public Guid BookingId { get; set; }
    public string MemberName { get; set; } = string.Empty;
    public string MemberCode { get; set; } = string.Empty;
    public string ClassTitle { get; set; } = string.Empty;
    public DateTime ClassStart { get; set; }
    public BookingStatus Status { get; set; }
    public bool CountsTowardLimit { get; set; }
}
