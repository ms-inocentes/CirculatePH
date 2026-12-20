using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace CirculatePH.Models
{
    public enum UserRole
    {
        Patient,
        Donor,
        BloodBank,
        Moderator
    }

    public class BloodRequest
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Patient name is required.")]
        public string PatientName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Birth date is required.")]
        [DataType(DataType.Date)]
        public DateTime BirthDate { get; set; } = new DateTime(2005, 1, 1);

        // Auto-computed age from BirthDate
        public int Age
        {
            get
            {
                var today = DateTime.Today;
                var age = today.Year - BirthDate.Year;
                if (BirthDate.Date > today.AddYears(-age)) age--;
                return age;
            }
        }

        [Required(ErrorMessage = "Blood type is required.")]
        public string BloodType { get; set; } = string.Empty;

        [Required(ErrorMessage = "Location is required.")]
        public string Location { get; set; } = string.Empty;

        public string RequestFor { get; set; } = "For Myself"; // "For Myself" or "For Someone Else"
        public bool IsEmergency { get; set; }
        public string? MedicalCertFileName { get; set; } // Simulated clear scan upload

        // "Verified by Hospital", "Pending Verification", or "Pending Admin Approval"
        public string VerificationTag { get; set; } = "Pending Admin Approval";
        public bool IsPublished { get; set; }
        public double DistanceKm { get; set; } = 3.2; // Radius check (starts at 5km)
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }

    public class DonorProfile
    {
        public string FullName { get; set; } = "Juan Dela Cruz";

        [DataType(DataType.Date)]
        public DateTime BirthDate { get; set; } = new DateTime(2005, 1, 1);

        // Auto-computed age from BirthDate
        public int Age
        {
            get
            {
                var today = DateTime.Today;
                var age = today.Year - BirthDate.Year;
                if (BirthDate.Date > today.AddYears(-age)) age--;
                return age;
            }
        }

        public double WeightKg { get; set; } = 60;
        public string BloodType { get; set; } = "O+";
        public DateTime? LastDonationDate { get; set; } = DateTime.Now.AddMonths(-4);
        public bool HasRecentTattooOrPiercing { get; set; } = false;
        public bool HasRecentIllness { get; set; } = false;
        public bool IsAnonymous { get; set; } = false;

        // Automated Eligibility Check
        public (bool IsEligible, List<string> Reasons) CheckEligibility()
        {
            var reasons = new List<string>();

            if (Age < 16 || Age > 65)
                reasons.Add("Age must be between 16 and 65 years old.");
            else if (Age < 18)
                reasons.Add("Note: Minors (16-17) require parental consent.");

            if (WeightKg < 50)
                reasons.Add("Weight must be at least 50 kg.");

            if (LastDonationDate.HasValue && LastDonationDate.Value > DateTime.Now.AddMonths(-3))
                reasons.Add("Last donation must be at least 3 months ago.");

            if (HasRecentTattooOrPiercing)
                reasons.Add("Tattoo, piercing, or acupuncture must be done at least 1 year prior.");

            if (HasRecentIllness)
                reasons.Add("Must be fully recovered from recent illness (cold, flu, fever, infection).");

            bool hardBlock = Age < 16 || Age > 65 || WeightKg < 50 ||
                             (LastDonationDate.HasValue && LastDonationDate.Value > DateTime.Now.AddMonths(-3)) ||
                             HasRecentTattooOrPiercing || HasRecentIllness;

            return (!hardBlock, reasons);
        }
    }

    public class BloodBankCenter
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Classification { get; set; } = string.Empty; // Hospital, Public, Private
        public string Location { get; set; } = string.Empty;
        public double DistanceKm { get; set; }
        public bool IsVerified { get; set; }
        public string AvailableTypes { get; set; } = string.Empty;
    }
}