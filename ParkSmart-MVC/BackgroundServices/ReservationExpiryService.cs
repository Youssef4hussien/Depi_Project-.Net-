using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.BackgroundServices;

/// <summary>Every 30 seconds, expires reservations whose time is over and frees their spots.</summary>
public class ReservationExpiryService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ReservationExpiryService> _logger;

    public ReservationExpiryService(IServiceScopeFactory scopeFactory, ILogger<ReservationExpiryService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // DbContext is Scoped, so every run needs its own scope.
                using var scope = _scopeFactory.CreateScope();
                var reservations = scope.ServiceProvider.GetRequiredService<IReservationService>();

                var expired = await reservations.ExpireOverdueAsync();
                if (expired > 0)
                    _logger.LogInformation("Expired {Count} reservation(s).", expired);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // One failed run must not stop the service.
                _logger.LogError(ex, "Reservation expiry run failed.");
            }

            try { await Task.Delay(Interval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }
}
