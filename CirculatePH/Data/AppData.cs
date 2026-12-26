using System;
using System.Collections.Generic;
using System.Linq;
using CirculatePH.Models;

namespace CirculatePH.Data
{
    // In-memory sample data. There is no database or login yet, so CurrentDonor
    // acts as the signed-in user ("Alex Reyes") until authentication is built.
    public static class AppData
    {
        public static DonorProfile CurrentDonor { get; set; } = new DonorProfile
        {
            FullName = "Alex Reyes",
            EmailAddress = "alex.reyes@example.com",
            BirthDate = new DateTime(1999, 3, 14),
            Location = "Quezon City",
            BloodType = "O+"
        };

        // Sample blood banks and stock levels for the prototype.
        public static List<BloodBankCenter> BloodBanks { get; set; } = new List<BloodBankCenter>
        {
            new BloodBankCenter
            {
                Id = 1, Name = "Philippine Red Cross - Port Area", Classification = "Public Blood Bank",
                Address = "Port Area, Manila", DistanceFromUserKm = 2.4, IsVerified = true,
                Inventory = new List<InventoryItem>
                {
                    new InventoryItem { BloodType = "O+", Units = 12 },
                    new InventoryItem { BloodType = "A+", Units = 8 },
                    new InventoryItem { BloodType = "B+", Units = 5 },
                    new InventoryItem { BloodType = "AB+", Units = 7 },
                    new InventoryItem { BloodType = "O-", Units = 2 }
                }
            },
            new BloodBankCenter
            {
                Id = 2, Name = "PGH Blood Bank", Classification = "Hospital",
                Address = "Taft Ave, Manila", DistanceFromUserKm = 3.8, IsVerified = true,
                Inventory = new List<InventoryItem>
                {
                    new InventoryItem { BloodType = "O+", Units = 9 },
                    new InventoryItem { BloodType = "A+", Units = 4 },
                    new InventoryItem { BloodType = "B+", Units = 3 }
                }
            },
            new BloodBankCenter
            {
                Id = 3, Name = "St. Luke's Blood Bank", Classification = "Hospital",
                Address = "E. Rodriguez, Quezon City", DistanceFromUserKm = 4.9, IsVerified = true,
                Inventory = new List<InventoryItem>
                {
                    new InventoryItem { BloodType = "A+", Units = 10 },
                    new InventoryItem { BloodType = "AB+", Units = 6 },
                    new InventoryItem { BloodType = "O-", Units = 1 }
                }
            },
            new BloodBankCenter
            {
                Id = 4, Name = "Philippine Heart Center", Classification = "Hospital",
                Address = "East Ave, Quezon City", DistanceFromUserKm = 7.2, IsVerified = true,
                Inventory = new List<InventoryItem>
                {
                    new InventoryItem { BloodType = "O+", Units = 7 },
                    new InventoryItem { BloodType = "B+", Units = 11 },
                    new InventoryItem { BloodType = "AB-", Units = 3 }
                }
            }
        };

        public static List<BloodRequest> Requests { get; set; } = new List<BloodRequest>();

        public static List<DonationHistoryItem> DonationHistory { get; set; } = new List<DonationHistoryItem>();

        public static int NextRequestId() => Requests.Count == 0 ? 1 : Requests.Max(r => r.Id) + 1;
    }
}
