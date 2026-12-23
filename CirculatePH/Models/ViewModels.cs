using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace CirculatePH.Models
{
    public static class BloodTypes
    {
        public static readonly string[] All = { "A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-" };
    }

    public class EligibilityCheck
    {
        public string Label { get; set; } = string.Empty;
        public bool Met { get; set; }
        public string Detail { get; set; } = string.Empty;
    }

    public class LoginViewModel
    {
        [Required(ErrorMessage = "This field is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        public string EmailAddress { get; set; } = string.Empty;

        [Required(ErrorMessage = "This field is required.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; }

        // The account type picked on the access page; checked against the real role after login.
        public UserRole Role { get; set; } = UserRole.User;

        public string? ReturnUrl { get; set; }
    }

    public class ProfilePageViewModel
    {
        public ProfileForm Form { get; set; } = new ProfileForm();
        public string EmailAddress { get; set; } = string.Empty;
        public int Age { get; set; }
        public bool HasLocation { get; set; }
        public List<DonationHistoryItem> History { get; set; } = new List<DonationHistoryItem>();
    }

    public class AdminDashboardViewModel
    {
        public int DonorCount { get; set; }
        public int BloodBankCount { get; set; }
        public int PendingBloodBankCount { get; set; }
        public int ActiveRequestCount { get; set; }
        public int EmergencyRequestCount { get; set; }
        public int UnverifiedRequestCount { get; set; }

        // What needs an admin's attention right now
        public List<BloodBankCenter> PendingBanks { get; set; } = new List<BloodBankCenter>();
        public List<BloodRequest> UnverifiedRequests { get; set; } = new List<BloodRequest>();
    }

    // One blood bank row on the admin Blood Banks page, with its owner's email.
    public class AdminBankRow
    {
        public BloodBankCenter Bank { get; set; } = new BloodBankCenter();
        public string OwnerEmail { get; set; } = string.Empty;
    }

    public class AdminBanksViewModel
    {
        public string Filter { get; set; } = "pending"; // pending, verified, all
        public List<AdminBankRow> Banks { get; set; } = new List<AdminBankRow>();
    }

    public class AdminRequestsViewModel
    {
        public string Filter { get; set; } = "pending"; // pending, verified, rejected, all
        public List<BloodRequest> Requests { get; set; } = new List<BloodRequest>();
    }

    public class AdminUserRow
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public bool IsSuspended { get; set; }
        public bool IsCurrentUser { get; set; }
    }

    public class AdminUsersViewModel
    {
        public string Filter { get; set; } = "all"; // all, User, BloodBank, Admin
        public List<AdminUserRow> Users { get; set; } = new List<AdminUserRow>();
    }

    public class HomeViewModel
    {
        public DonorProfile Donor { get; set; } = new DonorProfile();
        public string EligibilityLabel { get; set; } = "Not screened yet";
        public string EligibilityClass { get; set; } = "pill-muted";
        public List<BloodRequest> RecentRequests { get; set; } = new List<BloodRequest>();
        public int ActiveRequestCount { get; set; }
        public List<BloodBankCenter> Banks { get; set; } = new List<BloodBankCenter>();

        // Location-based list: HasLocation is false until the user shares their location;
        // NoneInRadius means nothing is within 5 km, so the nearest banks are shown instead.
        public bool HasLocation { get; set; }
        public bool NoneInRadius { get; set; }

        public string FirstName
        {
            get
            {
                var parts = (Donor.FullName ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
                return parts.Length == 0 ? "there" : parts[0];
            }
        }
    }

    // Separate form models keep posted data limited to the fields each page edits.
    public class NewRequestForm
    {
        [Required(ErrorMessage = "This field is required.")]
        public string PatientName { get; set; } = string.Empty;

        [Required(ErrorMessage = "This field is required.")]
        [DataType(DataType.Date)]
        public DateTime? BirthDate { get; set; }

        [Required(ErrorMessage = "This field is required.")]
        public string BloodType { get; set; } = string.Empty;

        [Required(ErrorMessage = "This field is required.")]
        [Range(1, 20, ErrorMessage = "Enter a valid number of units (1–20).")]
        public int? UnitsNeeded { get; set; } = 1;

        [Required(ErrorMessage = "This field is required.")]
        public string Location { get; set; } = string.Empty;

        [Required(ErrorMessage = "This field is required.")]
        public string RequestFor { get; set; } = "For Myself";

        [Required(ErrorMessage = "This field is required.")]
        public string Urgency { get; set; } = "Within 24 h";

        // Required for scheduled requests; otherwise filled in from the urgency.
        [DataType(DataType.Date)]
        public DateTime? NeededBy { get; set; }

        [Required(ErrorMessage = "This field is required.")]
        public string ContactNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "This field is required.")]
        public IFormFile? MedicalProof { get; set; }
    }

    public class DonorScreeningForm
    {
        [Required(ErrorMessage = "This field is required.")]
        [Range(30, 250, ErrorMessage = "Enter a valid weight in kg.")]
        public double? WeightKg { get; set; }

        [DataType(DataType.Date)]
        public DateTime? LastDonationDate { get; set; }

        public bool HasRecentTattooOrPiercing { get; set; }
        public bool HasRecentIllness { get; set; }
        public bool IsAnonymous { get; set; }
        public string? MedicalNotes { get; set; }
    }

    public class DonateViewModel
    {
        public DonorProfile Donor { get; set; } = new DonorProfile();
        public DonorScreeningForm Form { get; set; } = new DonorScreeningForm();
        public bool ShowForm { get; set; }
        public bool IsEligible { get; set; }
        public List<EligibilityCheck> Checks { get; set; } = new List<EligibilityCheck>();
        public List<string> Reasons { get; set; } = new List<string>();
        public List<BloodBankCenter> Banks { get; set; } = new List<BloodBankCenter>();
        public bool HasLocation { get; set; }
        public bool NoneInRadius { get; set; }
    }

    public class ProfileForm
    {
        [Required(ErrorMessage = "This field is required.")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "This field is required.")]
        public string ContactNumber { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        public DateTime? BirthDate { get; set; }

        public string? Location { get; set; }

        public string? BloodType { get; set; }
    }
}