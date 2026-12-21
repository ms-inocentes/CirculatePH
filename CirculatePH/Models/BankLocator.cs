namespace CirculatePH.Models;

// Works out how far each blood bank is from a user and picks the ones nearby.
public static class BankLocator
{
    public const double NearbyRadiusKm = 5;

    // Sets DistanceFromUserKm on each bank and returns them nearest first.
    // Banks without coordinates (or when the user's location is unknown) get no
    // distance and are listed last.
    public static List<BloodBankCenter> Rank(IEnumerable<BloodBankCenter> banks, double? userLat, double? userLng)
    {
        var list = banks.ToList();

        foreach (var bank in list)
        {
            bank.DistanceFromUserKm = userLat.HasValue && userLng.HasValue && bank.HasCoordinates
                ? BloodBankCenter.CalculateDistanceKm(userLat.Value, userLng.Value, bank.Latitude, bank.Longitude)
                : null;
        }

        return list
            .OrderBy(b => b.DistanceFromUserKm ?? double.MaxValue)
            .ThenBy(b => b.Name)
            .ToList();
    }

    public static List<BloodBankCenter> WithinRadius(IEnumerable<BloodBankCenter> ranked)
    {
        return ranked
            .Where(b => b.DistanceFromUserKm.HasValue && b.DistanceFromUserKm.Value <= NearbyRadiusKm)
            .ToList();
    }
}
