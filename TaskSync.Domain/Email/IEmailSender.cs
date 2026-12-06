namespace TaskSync.Domain.Email;

public interface IEmailSender
{
    Task SendAsync(EmailMessage email);
}