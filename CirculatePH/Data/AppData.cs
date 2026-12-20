using System;
using System.Collections.Generic;
using CirculatePH.Models;

namespace CirculatePH.Data
{
    public static class AppData
    {
        public static DonorProfile CurrentDonor { get; set; } = new DonorProfile();

        public static List<BloodBankCenter> BloodBanks { get; set; } = new List<BloodBankCenter>
        {
            new BloodBankCenter { Id = 1, Name = "Philippine Red Cross - Port Area", Classification = "Public Blood Bank", Location = "Manila", DistanceKm = 2.4, IsVerified = true, AvailableTypes = "O+, A+, B+, AB+, O-" },
            new BloodBankCenter { Id = 2, Name = "PGH Blood Bank", Classification = "Hospital", Location = "Taft Ave, Manila", DistanceKm = 3.8, IsVerified = true, AvailableTypes = "O+, A+, B+" },
            new BloodBankCenter { Id = 3, Name = "St. Luke's Blood Bank", Classification = "Hospital", Location = "E. Rodriguez, QC", DistanceKm = 4.9, IsVerified = true, AvailableTypes = "A+, AB+, O-" },
            new BloodBankCenter { Id = 4, Name = "Philippine Heart Center", Classification = "Hospital", Location = "East Ave, QC", DistanceKm = 7.2, IsVerified = true, AvailableTypes = "O+, B+, AB-" }
        };

        public static List<BloodRequest> Requests { get; set; } = new List<BloodRequest>();
    }
}