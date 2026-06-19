using SaleInZim.Application.Abstractions;

namespace SaleInZim.Api.Tests.Common;

public sealed class FakeTokenService : ITokenService
{
    public AccessToken CreateAccessToken(int userId, string email, string role) =>
        new($"fake-access-token-{userId}-{role}", new DateTime(2026, 6, 12, 8, 15, 0, DateTimeKind.Utc));
}

public sealed class FakeEmailSender : IEmailSender
{
    public List<(string To, string Subject, string Body)> Sent { get; } = [];

    public Task SendAsync(string to, string subject, string body, CancellationToken ct = default)
    {
        Sent.Add((to, subject, body));
        return Task.CompletedTask;
    }
}

public sealed class FakeCurrentUser(int userId, string role = "Owner") : ICurrentUser
{
    public int UserId => userId;
    public string Role => role;
}

public sealed class FakeFileStorage : IFileStorage
{
    public List<(string Reference, string FileName, string ContentType, byte[] Content)> Saved { get; } = [];

    public async Task<string> SaveAsync(
        string fileName, string contentType, Stream content, CancellationToken ct = default)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);
        var reference = $"saleinzim-files/{Saved.Count + 1}-{fileName}";
        Saved.Add((reference, fileName, contentType, buffer.ToArray()));
        return reference;
    }

    public Task<StoredFile?> OpenReadAsync(string reference, CancellationToken ct = default)
    {
        var match = Saved.FirstOrDefault(f => f.Reference == reference);
        return Task.FromResult(match.Reference is null
            ? null
            : new StoredFile(new MemoryStream(match.Content), match.ContentType));
    }
}
