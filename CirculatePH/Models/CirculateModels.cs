using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CirculatePH.Models
{
    public enum UserRole
    {
        User,
        BloodBank,
        Admin
    }

    public class SignUpViewModel
    {
        public UserRole Role { get; set; } = UserRole.User;

        [Required(ErrorMessage = "This field is required.")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "This field is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        public string EmailAddress { get; set; } = string.Empty;

        [Required(ErrorMessage = "This field is required.")]
        [DataType(DataType.Password)]
        [MinLength(8, ErrorMessage = "Password must be at least 8 characters.")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "This field is required.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "This field is required.")]
        public string ContactNumber { get; set; } = string.Empty;

        // Basic Information Fields
        [DataType(DataType.Date)]
        public DateTime? BirthDate { get; set; }
        public string Location { get; set; } = string.Empty;
        public string BloodType { get; set; } = string.Empty;
        public string? ProfilePictureFileName { get; set; }

        // Admin sign-up only: must match the access code set by the site owner
        // ("AdminSignUp:AccessCode" in configuration). Never stored.
        [DataType(DataType.Password)]
        public string? AdminAccessCode { get; set; }

        // Blood Bank Fields
        public string Classification { get; set; } = string.Empty; // Hospital, Public blood bank, Private blood bank, Mobile
        public string Address { get; set; } = string.Empty;
        public string? LogoFileName { get; set; }

        // Optional logo picked on the sign-up form (blood banks only). Saved by the
        // controller, which stores the generated file name in LogoFileName.
        [NotMapped]
        public Microsoft.AspNetCore.Http.IFormFile? Logo { get; set; }
    }

    public class BloodRequest
    {
        public int Id { get; set; }

        // The user who sent the request
        public string? RequesterId { get; set; }

        [Required(ErrorMessage = "This field is required.")]
        public string PatientName { get; set; } = string.Empty;

        [Required(ErrorMessage = "This field is required.")]
        [DataType(DataType.Date)]
        public DateTime? BirthDate { get; set; }

        // Auto-computed age
        public int Age
        {
            get
            {
                if (!BirthDate.HasValue) return 0;
                var today = DateTime.Today;
                var age = today.Year - BirthDate.Value.Year;
                if (BirthDate.Value.Date > today.AddYears(-age)) age--;
                return age;
            }
        }

        [Required(ErrorMessage = "This field is required.")]
        public string BloodType { get; set; } = string.Empty;

        [Required(ErrorMessage = "This field is required.")]
        [Range(1, 20, ErrorMessage = "Enter a valid number of units (1â€“20).")]
        public int UnitsNeeded { get; set; } = 1;

        [Required(ErrorMessage = "This field is required.")]
        public string Location { get; set; } = string.Empty;

        public string RequestFor { get; set; } = string.Empty; // "For Myself" or "For Someone Else"
        public string Urgency { get; set; } = string.Empty;    // "Emergency", "Within 24 h", "Scheduled"
        public bool IsEmergency => Urgency == "Emergency";

        public string? MedicalCertFileName { get; set; }
        public string? ContactNumber { get; set; }

        // Status & Verification
        public string VerificationTag { get; set; } = "Pending";
        public string Status { get; set; } = "Active"; // "Active", "Matched", "Declined", "Past"
        public string? MatchedBloodBank { get; set; }
        public string? DeclineReason { get; set; }
        public bool IsPublished { get; set; }
        public int AlertedBanksCount { get; set; } = 0;

        [NotMapped]
        public double? DistanceFromUserKm { get; set; }

        // The date the blood is needed by (defaults from urgency when left blank)
        [DataType(DataType.Date)]
        public DateTime? NeededBy { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }

    public class DonorProfile
    {
        public string FullName { get; set; } = string.Empty;
        public string EmailAddress { get; set; } = string.Empty;
        public string ContactNumber { get; set; } = string.Empty;
        public string? ProfilePictureFileName { get; set; }

        [DataType(DataType.Date)]
        public DateTime? BirthDate { get; set; }

        // Auto-computed age
        public int Age
        {
            get
            {
                if (!BirthDate.HasValue) return 0;
                var today = DateTime.Today;
                var age = today.Year - BirthDate.Value.Year;
                if (BirthDate.Value.Date > today.AddYears(-age)) age--;
                return age;
            }
        }

        public string Location { get; set; } = string.Empty;
        public string BloodType { get; set; } = string.Empty;

        // Filled out on the user's first click of "I Want to Donate", then saved
        public bool HasCompletedDonorScreening { get; set; } = false;
        public double? WeightKg { get; set; }
        public DateTime? LastDonationDate { get; set; }
        public bool HasRecentTattooOrPiercing { get; set; }
        public bool HasRecentIllness { get; set; }
        public bool IsAnonymous { get; set; }
        public string MedicalNotes { get; set; } = string.Empty;

        public (bool IsEligible, List<string> Reasons) CheckEligibility()
        {
            var reasons = new List<string>();

            if (!BirthDate.HasValue)
                reasons.Add("Birth date is required.");
            else if (Age < 16 || Age > 65)
                reasons.Add("Age must be between 16 and 65 years old.");
            else if (Age < 18)
                reasons.Add("Note: Minors (16â€“17) require parental consent.");

            if (!WeightKg.HasValue || WeightKg.Value < 50)
                reasons.Add("Weight must be at least 50 kg.");

            if (LastDonationDate.HasValue && LastDonationDate.Value > DateTime.Now.AddMonths(-3))
                reasons.Add("Last donation must be at least 3 months ago.");

            if (HasRecentTattooOrPiercing)
                reasons.Add("Tattoo, piercing, or acupuncture must be done at least 1 year prior.");

            if (HasRecentIllness)
                reasons.Add("Must be fully recovered from recent illness (cold, flu, fever, infection).");

            bool hardBlock = !BirthDate.HasValue || Age < 16 || Age > 65 ||
                             !WeightKg.HasValue || WeightKg.Value < 50 ||
                             (LastDonationDate.HasValue && LastDonationDate.Value > DateTime.Now.AddMonths(-3)) ||
                             HasRecentTattooOrPiercing || HasRecentIllness;

            return (!hardBlock, reasons);
        }
    }

    public class InventoryItem
    {
        public int Id { get; set; }
        public string BloodType { get; set; } = string.Empty;
        public int Units { get; set; }

        // Color-coded status rules for Dashboard & Requests tab
        public string Status => Units <= 3 ? "Critical" : (Units <= 6 ? "Low" : "OK");
        public string BadgeClass => Units <= 3 ? "badge-critical" : (Units <= 6 ? "badge-low" : "badge-ok");
    }

    public class BloodBankCenter
    {
        public int Id { get; set; }

        // The blood bank account that manages this center (null for sample centers)
        public string? OwnerUserId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Classification { get; set; } = string.Empty; // Hospital, Public blood bank, Private blood bank, Mobile
        public string Address { get; set; } = string.Empty;
        public string Hotline { get; set; } = string.Empty;
        public string EmailAddress { get; set; } = string.Empty;
        public string? LogoFileName { get; set; }

        // 0, 0 means "location not set yet"
        public double Latitude { get; set; }
        public double Longitude { get; set; }

        // Worked out per user from their saved location; never stored.
        [NotMapped]
        public double? DistanceFromUserKm { get; set; }

        public bool HasCoordinates => Latitude != 0 || Longitude != 0;

        public bool IsVerified { get; set; }
        public bool IsInPhList { get; set; } = true;
        public string OperatingStatus { get; set; } = "Open today";

        public List<InventoryItem> Inventory { get; set; } = new List<InventoryItem>();

        public static double CalculateDistanceKm(double lat1, double lon1, double lat2, double lon2)
        {
            const double R = 6371.0;
            double dLat = (lat2 - lat1) * Math.PI / 180.0;
            double dLon = (lon2 - lon1) * Math.PI / 180.0;

            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                       Math.Cos(lat1 * Math.PI / 180.0) * Math.Cos(lat2 * Math.PI / 180.0) *
                       Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

            double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            return Math.Round(R * c, 1);
        }
    }

    public class DonorAppointment
    {
        public int Id { get; set; }
        public string DonorName { get; set; } = string.Empty;
        public string BloodType { get; set; } = string.Empty;
        public string TimeSlot { get; set; } = string.Empty;
        public string Status { get; set; } = "Eligible"; // Eligible, Screening, Completed
        public bool IsAnonymous { get; set; }
        public DateTime Date { get; set; } = DateTime.Today;
        public string BloodBankName { get; set; } = string.Empty;
    }

    public class DonationHistoryItem
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string BloodBankName { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public string Status { get; set; } = "Completed";
    }
}
