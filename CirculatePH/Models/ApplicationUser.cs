using Microsoft.AspNetCore.Identity;

namespace CirculatePH.Models;

// One account type for everyone. The role (User, BloodBank, Admin) is stored
// separately by ASP.NET Core Identity.
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public string ContactNumber { get; set; } = string.Empty;
    public DateTime? BirthDate { get; set; }
    public string Location { get; set; } = string.Empty;

    // Saved from the browser's location prompt; used for the 5 km nearby blood bank search.
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public DateTime? LocationUpdatedAt { get; set; }

    public string BloodType { get; set; } = string.Empty;
    public string? ProfilePictureFileName { get; set; }

    // Donor screening answers (filled in on the first "I Want to Donate")
    public bool HasCompletedDonorScreening { get; set; }
    public double? WeightKg { get; set; }
    public DateTime? LastDonationDate { get; set; }
    public bool HasRecentTattooOrPiercing { get; set; }
    public bool HasRecentIllness { get; set; }
    public bool IsAnonymous { get; set; }
    public string MedicalNotes { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // "Alex Reyes" -> "AR"
    public string Initials
    {
        get
        {
            var parts = (FullName ?? string.Empty)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length == 0) return "?";
            if (parts.Length == 1) return parts[0][..1].ToUpperInvariant();
            return (parts[0][..1] + parts[^1][..1]).ToUpperInvariant();
        }
    }

    // Eligibility rules live on DonorProfile, so pages work with that view of the user.
    public DonorProfile ToDonorProfile() => new DonorProfile
    {
        FullName = FullName,
        EmailAddress = Email ?? string.Empty,
        ContactNumber = ContactNumber,
        ProfilePictureFileName = ProfilePictureFileName,
        BirthDate = BirthDate,
        Location = Location,
        BloodType = BloodType,
        HasCompletedDonorScreening = HasCompletedDonorScreening,
        WeightKg = WeightKg,
        LastDonationDate = LastDonationDate,
        HasRecentTattooOrPiercing = HasRecentTattooOrPiercing,
        HasRecentIllness = HasRecentIllness,
        IsAnonymous = IsAnonymous,
        MedicalNotes = MedicalNotes
    };
}
