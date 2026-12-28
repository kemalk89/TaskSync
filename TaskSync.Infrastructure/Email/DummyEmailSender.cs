using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

using TaskSync.Domain.Email;

namespace TaskSync.Infrastructure.Email;

public class DummyEmailSender : IEmailSender
{
    /// <summary>
    /// <code>
    /// # On macOS, type in terminal:
    /// open ~/Library/Application\ Support/task-sync/emails 
    /// </code>
    /// </summary>
    private readonly string _directoryPath;

    public DummyEmailSender()
    {
        if (!IsNonProduction())
        {
            throw new InvalidOperationException($"{nameof(DummyEmailSender)} is only allowed in Development or Test.");   
        }

        var root = Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolderOption.Create);
        if (string.IsNullOrWhiteSpace(root))
        {
            throw new InvalidOperationException("No local application data folder.");
        }

        _directoryPath = Path.Combine(root, "task-sync", "emails");
        Directory.CreateDirectory(_directoryPath);
    }

    public Task SendAsync(EmailMessage email)
    {
        var fileName = $"{DateTime.UtcNow:yyyyMMdd_HHmmss_fff}_{GetEmailHash(email.To)}.html";
        Directory.CreateDirectory(_directoryPath);
        File.WriteAllText(Path.Combine(_directoryPath, fileName), email.Body);

        return Task.CompletedTask;
    }

    /// <summary>
    /// This method is only intended for development / test environment.
    /// </summary>
    public async Task<string> GetLatestVerificationCodeAsync(string? email = null)
    {
        var searchPattern = email == null ? "*" : $"*_{GetEmailHash(email)}.html";
        var latestFile = new DirectoryInfo(_directoryPath)
                             .EnumerateFiles(searchPattern, SearchOption.TopDirectoryOnly)
                             .OrderByDescending(file => file.LastWriteTimeUtc)
                             .FirstOrDefault()
                         ?? throw new FileNotFoundException("No matching email files found.");
    
        string content = await File.ReadAllTextAsync(latestFile.FullName);
        
        return ExtractVerificationCode(content);
    }

    private static string GetEmailHash(string email)
    {
        var normalizedEmail = email.Trim().ToUpperInvariant();
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalizedEmail)));
    }

    private static string ExtractVerificationCode(string htmlBody)
    {
        var match = Regex.Match(
            htmlBody,
            @"<code\b[^>]*>\s*(?<code>[^<]+?)\s*</code>",
            RegexOptions.IgnoreCase | RegexOptions.Singleline,
            TimeSpan.FromMilliseconds(100));

        if (!match.Success)
        {
            throw new InvalidOperationException("Verification code element not found.");
        }

        return WebUtility.HtmlDecode(match.Groups["code"].Value).Trim();
    }

    private static bool IsNonProduction()
    {
        var env = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
                  ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT");
        
        var nonProd =
            string.Equals(env, "Development", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(env, "Test", StringComparison.OrdinalIgnoreCase);

        return nonProd;
    }
}