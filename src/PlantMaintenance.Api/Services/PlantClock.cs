namespace PlantMaintenance.Api.Services;

public static class PlantClock
{
    /// <summary>The plant's current calendar date (the server's local time zone).</summary>
    public static DateOnly Today(TimeProvider clock) => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
}
