using Microsoft.Extensions.Options;

namespace ServiceCore.Application.AdSync
{
    public class AdSyncHostedService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<AdSyncHostedService> _logger;
        private readonly ActiveDirectorySettings _settings;

        public AdSyncHostedService(IServiceScopeFactory scopeFactory, ILogger<AdSyncHostedService> logger, IOptions<ActiveDirectorySettings> settings)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
            _settings = settings.Value;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!_settings.Enabled)
            {
                _logger.LogInformation("Active Directory synchronization is disabled.");
                return;
            }

            var interval = TimeSpan.FromMinutes(Math.Max(1, _settings.SyncIntervalMinutes));
            using var timer = new PeriodicTimer(interval);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var orchestrator = scope.ServiceProvider.GetRequiredService<ServiceCore.Infrastructure.ActiveDirectory.IPermissionSyncOrchestrator>();
                    await orchestrator.RunAsync("Scheduled", stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Scheduled AD/GPO synchronization failed.");
                }

                await timer.WaitForNextTickAsync(stoppingToken);
            }
        }
    }
}
