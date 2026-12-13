namespace ParkSmart_MVC.Services;

/// <summary>
/// Small result object returned by services so controllers stay thin.
/// GarageId lets the controller redirect back to the right garage page.
/// </summary>
public record ServiceResult(bool Success, string? Error = null, int? GarageId = null, string? Message = null)
{
    public static ServiceResult Ok(int? garageId = null, string? message = null) =>
        new(true, null, garageId, message);

    public static ServiceResult Fail(string error, int? garageId = null) =>
        new(false, error, garageId, null);
}
