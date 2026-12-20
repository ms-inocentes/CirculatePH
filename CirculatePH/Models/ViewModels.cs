using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace CirculatePH.Models
{
    public static class BloodTypes
    {
        public static readonly string[] All = { "A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-" };
    }

    public static class DonorProfileExtensions
    {
        // "Alex Reyes" -> "AR"
        public static string Initials(this DonorProfile donor)
        {
            var parts = (donor.FullName ?? string.Empty)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length == 0) return "?";
            if (parts.Length == 1) return parts[0][..1].ToUpperInvariant();
            return (parts[0][..1] + parts[^1][..1]).ToUpperInvariant();
        }
    }

    public class HomeViewModel
    {
        public DonorProfile Donor { get; set; } = new DonorProfile();
        public string EligibilityLabel { get; set; } = "Not screened yet";
        public string EligibilityClass { get; set; } = "pill-muted";
        public List<BloodRequest> RecentRequests { get; set; } = new List<BloodRequest>();
        public int ActiveRequestCount { get; set; }
        public List<BloodBankCenter> Banks { get; set; } = new List<BloodBankCenter>();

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

        [Required(ErrorMessage = "This field is required.")]
        public string ContactNumber { get; set; } = string.Empty;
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
        public List<string> Reasons { get; set; } = new List<string>();
        public List<BloodBankCenter> Banks { get; set; } = new List<BloodBankCenter>();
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
