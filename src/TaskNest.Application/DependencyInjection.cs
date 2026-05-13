using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using TaskNest.Application.Security;
using TaskNest.Core.Interfaces;

namespace TaskNest.Application;

/// <summary>Application katmanı servis kayıt extension metodu. Program.cs'ten builder.Services.AddApplication() şeklinde çağrılır.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // AutoMapper — tüm profilleri otomatik tarar
        services.AddAutoMapper(Assembly.GetExecutingAssembly());

        // FluentValidation — tüm validator'ları otomatik kayıt eder
        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

        // Password hasher — BCrypt implementation Application'da çünkü paket buraya ait
        services.AddScoped<IPasswordHasher, BCryptPasswordHasher>();

        return services;
    }
}
