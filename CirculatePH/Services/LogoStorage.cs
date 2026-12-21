namespace CirculatePH.Services;

// Checks and saves blood bank logos picked on the sign-up form.
public static class LogoStorage
{
    private const long MaxBytes = 2 * 1024 * 1024;
    private static readonly string[] AllowedExtensions = { ".png", ".jpg", ".jpeg", ".webp" };

    // Returns an error message, or null when the file is fine to save.
    public static async Task<string?> ValidateAsync(IFormFile file)
    {
        if (file.Length == 0)
            return "The file is empty.";

        if (file.Length > MaxBytes)
            return "Logo must be 2 MB or smaller.";

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            return "Logo must be a PNG, JPG, or WebP image.";

        if (file.Length < 12)
            return "That file doesn't look like a valid image.";

        // Check the first bytes so a renamed file of another type is rejected.
        var header = new byte[12];
        using (var stream = file.OpenReadStream())
        {
            await stream.ReadExactlyAsync(header.AsMemory());
        }

        var isPng = header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47;
        var isJpeg = header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
        var isWebp = header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
                     header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50;

        return isPng || isJpeg || isWebp ? null : "That file doesn't look like a valid image.";
    }

    // Saves a validated logo under wwwroot/uploads/logos with a random name and returns that name.
    public static async Task<string> SaveAsync(IFormFile file, string webRootPath)
    {
        var folder = Path.Combine(webRootPath, "uploads", "logos");
        Directory.CreateDirectory(folder);

        var fileName = Guid.NewGuid().ToString("N") + Path.GetExtension(file.FileName).ToLowerInvariant();
        await using var output = File.Create(Path.Combine(folder, fileName));
        await file.CopyToAsync(output);
        return fileName;
    }
}
