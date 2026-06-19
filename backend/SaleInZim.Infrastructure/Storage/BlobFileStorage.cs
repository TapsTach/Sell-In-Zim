using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using SaleInZim.Application.Abstractions;

namespace SaleInZim.Infrastructure.Storage;

/// <summary>
/// Azure Blob Storage implementation of the file storage port (Azurite locally via the Aspire
/// "files" blob resource). The returned reference is "container/blobName".
/// </summary>
public sealed class BlobFileStorage(BlobServiceClient blobServiceClient) : IFileStorage
{
    private const string ContainerName = "saleinzim-files";

    public async Task<string> SaveAsync(
        string fileName, string contentType, Stream content, CancellationToken ct = default)
    {
        var container = blobServiceClient.GetBlobContainerClient(ContainerName);
        await container.CreateIfNotExistsAsync(cancellationToken: ct);

        var blobName = $"{Guid.NewGuid():N}-{Path.GetFileName(fileName)}";
        var blob = container.GetBlobClient(blobName);
        await blob.UploadAsync(
            content,
            new BlobUploadOptions { HttpHeaders = new BlobHttpHeaders { ContentType = contentType } },
            ct);

        return $"{ContainerName}/{blobName}";
    }

    public async Task<StoredFile?> OpenReadAsync(string reference, CancellationToken ct = default)
    {
        var separator = reference.IndexOf('/');
        if (separator <= 0 || separator == reference.Length - 1)
        {
            return null;
        }

        var blob = blobServiceClient
            .GetBlobContainerClient(reference[..separator])
            .GetBlobClient(reference[(separator + 1)..]);

        if (!await blob.ExistsAsync(ct))
        {
            return null;
        }

        var properties = await blob.GetPropertiesAsync(cancellationToken: ct);
        var stream = await blob.OpenReadAsync(cancellationToken: ct);
        return new StoredFile(stream, properties.Value.ContentType);
    }
}
