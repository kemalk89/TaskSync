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
}