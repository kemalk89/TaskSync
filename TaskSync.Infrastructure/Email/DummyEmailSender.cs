using System.Net;
using System.Text.RegularExpressions;

using TaskSync.Domain.Email;

namespace TaskSync.Infrastructure.Email;

public class DummyEmailSender : IEmailSender
{
    private const string DirectoryPath = "./../emails";

    public Task SendAsync(EmailMessage email)
    {
        var fileName = $"{DateTime.UtcNow:yyyyMMdd_HHmmss_fff}.html";
        Directory.CreateDirectory(DirectoryPath);
        
        File.WriteAllText($"{DirectoryPath}/{fileName}", email.Body);

        return Task.CompletedTask;
    }

    /// <summary>
    /// This method is only intended for development / test environment.
    /// </summary>
    public async Task<string> GetLatestVerificationCodeAsync()
    {
        var emailsDirectory = AppContext.BaseDirectory + "../emails";
        var latestFile = new DirectoryInfo(emailsDirectory)
                             .EnumerateFiles("*", SearchOption.TopDirectoryOnly)
                             .OrderByDescending(f => f.LastWriteTimeUtc)
                             .FirstOrDefault()
                         ?? throw new FileNotFoundException("No files found in the solution root directory.");

        string content = await File.ReadAllTextAsync(latestFile.FullName);
        
        return ExtractVerificationCode(content);
    }
    
    private string ExtractVerificationCode(string htmlBody)
    {
        var match = Regex.Match(
            htmlBody,
            @"<code\b[^>]*>\s*(?<code>[^<]+?)\s*</code>",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);

        if (!match.Success)
        {
            throw new InvalidOperationException("Verification code element not found.");
        }

        return WebUtility.HtmlDecode(match.Groups["code"].Value).Trim();
    }
}