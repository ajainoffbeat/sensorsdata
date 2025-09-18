using Microsoft.EntityFrameworkCore;
using SensorApi.Data;

namespace SensorApi.Services
{
    public class PurgeOldReadingsService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<PurgeOldReadingsService> _logger;

        public PurgeOldReadingsService(IServiceProvider serviceProvider, ILogger<PurgeOldReadingsService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<SensorDbContext>();
                    var cutoff = DateTime.UtcNow.AddHours(-24);

                    var deleted = await db.Readings
                        .Where(r => r.Timestamp < cutoff)
                        .ExecuteDeleteAsync(stoppingToken);

                    if (deleted > 0)
                    {
                        _logger.LogInformation("Purged {Count} old readings", deleted);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error while purging old readings");
                }

                try
                {
                    await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
                }
                catch (TaskCanceledException)
                {
                    break;
                }
            }
        }
    }
}


