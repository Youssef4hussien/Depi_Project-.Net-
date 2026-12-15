
using Microsoft.Extensions.Options;
using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.BackgroundServices;

/// <summary>
/// Expires reservations whose hold time has run out and frees their spots.
/// </summary>
public class ReservationExpiryService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ReservationOptions _options;
    private readonly ILogger<ReservationExpiryService> _logger;

    public ReservationExpiryService(
        IServiceScopeFactory scopeFactory,
        IOptions<ReservationOptions> options,
        ILogger<ReservationExpiryService> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(
            Math.Max(5, _options.ExpiryCheckIntervalSeconds));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();

                var reservations = scope.ServiceProvider
                    .GetRequiredService<IReservationService>();

                var count = await reservations.ExpireDueReservationsAsync(stoppingToken);

                if (count > 0)
                    _logger.LogInformation("Expired {Count} reservation(s).", count);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Error while expiring reservations.");
            }

            try
            {
                await Task.Delay(interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
