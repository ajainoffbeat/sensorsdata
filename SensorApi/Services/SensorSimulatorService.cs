using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SensorApi.Data;
using SensorApi.Hubs;
using SensorApi.Models;
using System.Collections.Concurrent;

namespace SensorApi.Services
{
    public class SensorSimulatorService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly IHubContext<SensorHub> _hubContext;
        private readonly ILogger<SensorSimulatorService> _logger;

        private readonly Random _random = new();

        public SensorSimulatorService(IServiceProvider serviceProvider, IHubContext<SensorHub> hubContext, ILogger<SensorSimulatorService> logger)
        {
            _serviceProvider = serviceProvider;
            _hubContext = hubContext;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // Target: ~1,000 readings/sec across multiple sensors
            const int totalPerSecond = 1000;
            var sensorIds = Enumerable.Range(1, 20).Select(i => $"sensor-{i:00}").ToArray();

            var delay = TimeSpan.FromMilliseconds(1000.0 / 20); // 50 ms slices → ~20 batches/sec
            var perSlice = totalPerSecond / 20; // ~50 readings per slice

            while (!stoppingToken.IsCancellationRequested)
            {
                var now = DateTime.UtcNow;
                var readings = new List<SensorReading>(perSlice);

                for (int i = 0; i < perSlice; i++)
                {
                    var sensorId = sensorIds[_random.Next(sensorIds.Length)];
                    var value = 100 + _random.NextDouble() * 80; // 100-180 range with spikes
                    if (_random.NextDouble() < 0.02)
                    {
                        value += 100; // occasional spike
                    }

                    readings.Add(new SensorReading
                    {
                        SensorId = sensorId,
                        Value = Math.Round(value, 2),
                        Timestamp = now
                    });
                }

                // Broadcast to clients first to keep UI snappy
                await _hubContext.Clients.All.SendAsync("reading", readings, stoppingToken);

                // Persist to SQLite
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<SensorDbContext>();
                    await db.Readings.AddRangeAsync(readings, stoppingToken);
                    await db.SaveChangesAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to persist readings batch");
                }

                try
                {
                    await Task.Delay(delay, stoppingToken);
                }
                catch (TaskCanceledException)
                {
                    break;
                }
            }
        }
    }
}


