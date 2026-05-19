using System.Net.Http.Headers;
using System.Text;
using Hangfire.Dashboard;

namespace TaskNest.Api.Filters;

/// <summary>Hangfire dashboard'u Basic Auth ile korur. Credentials appsettings'ten okunur.</summary>
public class HangfireDashboardAuthFilter : IDashboardAuthorizationFilter
{
    private readonly string _expectedUser;
    private readonly string _expectedPassword;

    public HangfireDashboardAuthFilter(string user, string password)
    {
        _expectedUser = user;
        _expectedPassword = password;
    }

    public bool Authorize(DashboardContext context)
    {
        var httpContext = context.GetHttpContext();

        // Geliştirme ortamında erişimi serbest bırak
        if (httpContext.RequestServices
                .GetRequiredService<IWebHostEnvironment>()
                .IsDevelopment())
            return true;

        var header = httpContext.Request.Headers["Authorization"].ToString();
        if (string.IsNullOrEmpty(header) || !header.StartsWith("Basic "))
        {
            Challenge(httpContext);
            return false;
        }

        try
        {
            var credentials = Encoding.UTF8.GetString(
                Convert.FromBase64String(header["Basic ".Length..]));
            var colon = credentials.IndexOf(':');
            if (colon < 0) { Challenge(httpContext); return false; }

            var user = credentials[..colon];
            var pass = credentials[(colon + 1)..];

            if (user == _expectedUser && pass == _expectedPassword)
                return true;
        }
        catch
        {
            // Geçersiz base64 — erişim reddedildi
        }

        Challenge(httpContext);
        return false;
    }

    private static void Challenge(HttpContext ctx)
    {
        ctx.Response.StatusCode = 401;
        ctx.Response.Headers["WWW-Authenticate"] = "Basic realm=\"Hangfire Dashboard\"";
    }
}
