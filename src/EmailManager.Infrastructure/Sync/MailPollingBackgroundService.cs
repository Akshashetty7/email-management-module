using EmailManager.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EmailManager.Infrastructure.Sync;

public class MailPollingBackgroundService : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMinutes(2);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<MailPollingBackgroundService> _logger;

    public MailPollingBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<MailPollingBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await PollAllAccountsAsync(stoppingToken);

            try
            {
                await Task.Delay(PollInterval, stoppingToken);
            }
            catch (TaskCanceledException)
            {
                break;
            }
        }
    }

    private async Task PollAllAccountsAsync(CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EmailManagerDbContext>();
        var syncService = scope.ServiceProvider.GetRequiredService<MailSyncService>();

        var activeAccountIds = await db.MailAccounts
            .Where(a => a.IsActive)
            .Select(a => a.Id)
            .ToListAsync(stoppingToken);

        foreach (var accountId in activeAccountIds)
        {
            try
            {
                var newMessageCount = await syncService.SyncAccountAsync(accountId, stoppingToken);
                _logger.LogInformation(
                    "Synced mail account {AccountId}: {NewMessageCount} new messages.",
                    accountId,
                    newMessageCount);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to sync mail account {AccountId}.", accountId);
            }
        }
    }
}
