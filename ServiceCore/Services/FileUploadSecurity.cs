using Microsoft.AspNetCore.Http;

namespace ServiceCore.Services;

public static class FileUploadSecurity
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".png", ".jpg", ".jpeg", ".gif", ".webp", ".txt", ".csv",
        ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".zip", ".rar", ".7z",
        ".mp4", ".webm", ".mkv", ".avi", ".mov"
    };

    public static bool IsAllowedExtension(string? fileName) =>
        !string.IsNullOrWhiteSpace(fileName)
        && AllowedExtensions.Contains(Path.GetExtension(fileName));

    public static async Task<bool> HasKnownSignatureAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        await using var stream = file.OpenReadStream();
        var header = new byte[12];
        var read = await stream.ReadAsync(header.AsMemory(0, header.Length), cancellationToken);
        if (read == 0) return false;

        return extension switch
        {
            ".pdf" => StartsWith(header, read, 0x25, 0x50, 0x44, 0x46),
            ".png" => StartsWith(header, read, 0x89, 0x50, 0x4E, 0x47),
            ".jpg" or ".jpeg" => StartsWith(header, read, 0xFF, 0xD8, 0xFF),
            ".gif" => StartsWith(header, read, 0x47, 0x49, 0x46, 0x38),
            ".webp" => StartsWith(header, read, 0x52, 0x49, 0x46, 0x46)
                && ContainsAt(header, read, 8, 0x57, 0x45, 0x42, 0x50),
            ".zip" or ".docx" or ".xlsx" or ".pptx" => StartsWith(header, read, 0x50, 0x4B, 0x03, 0x04),
            ".doc" or ".xls" or ".ppt" => StartsWith(header, read, 0xD0, 0xCF, 0x11, 0xE0),
            ".rar" => StartsWith(header, read, 0x52, 0x61, 0x72, 0x21, 0x1A, 0x07),
            ".7z" => StartsWith(header, read, 0x37, 0x7A, 0xBC, 0xAF, 0x27, 0x1C),
            ".mp4" or ".mov" => ContainsAt(header, read, 4, 0x66, 0x74, 0x79, 0x70),
            ".webm" or ".mkv" => StartsWith(header, read, 0x1A, 0x45, 0xDF, 0xA3),
            ".avi" => StartsWith(header, read, 0x52, 0x49, 0x46, 0x46),
            ".txt" or ".csv" => true,
            _ => false
        };
    }

    private static bool StartsWith(byte[] data, int length, params byte[] signature) =>
        length >= signature.Length && signature.AsSpan().SequenceEqual(data.AsSpan(0, signature.Length));

    private static bool ContainsAt(byte[] data, int length, int offset, params byte[] signature) =>
        length >= offset + signature.Length
        && signature.AsSpan().SequenceEqual(data.AsSpan(offset, signature.Length));
}
