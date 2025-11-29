using Hangfire.Dashboard;

namespace VentanillaUnica.Web.Filters;

public class HangfireAuthorizationFilter : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        var httpContext = context.GetHttpContext();

        // Allow only authenticated users in "Administrador" role
        // Note: For demo simplicity, we might just check IsAuthenticated if roles aren't fully seeded/assigned in current session flow
        // But prompt implies rigorous security.

        return httpContext.User.Identity?.IsAuthenticated == true &&
               httpContext.User.IsInRole("Administrador");
    }
}
