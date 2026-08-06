namespace Meeting.Application.Meetings;

/// <summary>
/// Demo scripted meetings are opt-in for non-Production only.
/// Set ALLOW_DEMO_MODE=true in Development to enable CreateMeetingRequest.Demo.
/// </summary>
public static class DemoMode
{
    public static bool IsProductionEnvironment()
    {
        var env = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
                  ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
                  ?? "Production";
        return string.Equals(env, "Production", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsAllowed()
    {
        if (IsProductionEnvironment()) return false;
        return string.Equals(
            Environment.GetEnvironmentVariable("ALLOW_DEMO_MODE"),
            "true",
            StringComparison.OrdinalIgnoreCase);
    }

    public static void EnsureDemoAllowed(bool demoRequested)
    {
        if (!demoRequested) return;
        if (!IsAllowed())
        {
            throw new InvalidOperationException(
                "Demo mode is disabled. Set ALLOW_DEMO_MODE=true in a non-Production environment, or create a live meeting.");
        }
    }
}
