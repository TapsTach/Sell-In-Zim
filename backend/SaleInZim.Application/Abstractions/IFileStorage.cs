namespace SaleInZim.Application.Abstractions;

/// <summary>Blob storage port. Implemented in Infrastructure with Azure Blob Storage (Azurite locally).</summary>
public interface IFileStorage
{
    /// <returns>An opaque reference to the stored file, suitable for persisting on an entity.</returns>
    Task<string> SaveAsync(string fileName, string contentType, Stream content, CancellationToken ct = default);

    /// <returns>The stored file's content stream and content type, or null when the reference does not resolve.</returns>
    Task<StoredFile?> OpenReadAsync(string reference, CancellationToken ct = default);
}

public sealed record StoredFile(Stream Content, string ContentType);
