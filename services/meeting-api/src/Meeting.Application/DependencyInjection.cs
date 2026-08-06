using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace Meeting.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddMeetingApplication(this IServiceCollection services)
    {
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly()));
        return services;
    }
}
