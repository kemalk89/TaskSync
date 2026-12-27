using Microsoft.EntityFrameworkCore;

using TaskSync.Infrastructure;

namespace TaskSync.BackgroundTasks;

/// <summary>
/// This service (timed background task) is running in background periodically and deletes expired
/// email verification codes from the database.
/// </summary>
public class EmailVerificationCodeCleanupBackgroundService : BackgroundService
{
    private readonly ILogger<EmailVerificationCodeCleanupBackgroundService> _logger;
    private readonly IConfiguration _configuration;
    private readonly IServiceProvider _services;

    public EmailVerificationCodeCleanupBackgroundService(
        ILogger<EmailVerificationCodeCleanupBackgroundService> logger, 
        IConfiguration configuration, 
        IServiceProvider services)
    {
        _logger = logger;
        _configuration = configuration;
        _services = services;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("EmailVerificationCodeCleanupBackgroundService is starting.");

        // TTL (time to live) in minutes
        var ttlMinutes = _configuration.GetValue<int>("Email:EmailVerificationCodeTtlInMins");
        
        await DoWorkAsync(stoppingToken);
        
        using PeriodicTimer timer = new(TimeSpan.FromMinutes(ttlMinutes));

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await DoWorkAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("EmailVerificationCodeCleanupBackgroundService is stopping.");
        }
    }
    
    private async Task DoWorkAsync(CancellationToken cancellationToken)
    {
        _logger.LogDebug("EmailVerificationCodeCleanupBackgroundService is running.");

        using (var scope = _services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<DatabaseContext>();

            var nowUtc = DateTimeOffset.UtcNow;

            var deletedCount = await dbContext.EmailVerificationCodes
                .Where(code => code.ExpiresAtUtc <= nowUtc)
                .ExecuteDeleteAsync(cancellationToken);

            if (deletedCount > 0)
            {
                _logger.LogInformation(
                    "EmailVerificationCodeCleanupBackgroundService deleted {Count} expired email verification codes.",
                    deletedCount);            
            }
        }
    }
}