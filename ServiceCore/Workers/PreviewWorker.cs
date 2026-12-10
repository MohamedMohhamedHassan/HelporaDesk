using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace ServiceCore.Workers
{
    /// <summary>
    /// Preview worker stub. In Phase 1, all previews (video streaming, PDF inline, MS Office online)
    /// are generated on-the-fly dynamically. This worker exists as a placeholder if heavy backend
    /// processing (like generating thumbnails for heavy CAD files) is needed later.
    /// </summary>
    public class PreviewWorker : BackgroundService
    {
        private readonly ILogger<PreviewWorker> _logger;

        public PreviewWorker(ILogger<PreviewWorker> logger)
        {
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("PreviewWorker started. (No-op in current phase, all previews are dynamic)");

            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
            }
        }
    }
}
