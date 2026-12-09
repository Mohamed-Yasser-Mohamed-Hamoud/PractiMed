namespace PractiMed.Api.Entities;

/// <summary>
/// Fallback image store: the bytes live in the database instead of a folder. Unused unless
/// Uploads:Store is set to "Database"; the table is created either way so the switch needs no deploy.
/// </summary>
public class StoredImage
{
    public int Id { get; set; }
    public string Key { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public int ByteSize { get; set; }
    public byte[] Bytes { get; set; } = Array.Empty<byte>();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
