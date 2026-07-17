using AutoMapper;
using LMS.Application.Abstractions;
using LMS.Application.Interfaces;
using LMS.Infrastructure.Authentication;
using LMS.Infrastructure.Email;
using LMS.Infrastructure.Identity;
using LMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LMS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(o => o.UseSqlServer(configuration.GetConnectionString("LmsDatabase")));
        services.AddAutoMapper(_ => { }, typeof(DependencyInjection).Assembly);
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
      
        services.AddIdentity<AppUser, IdentityRole>(o =>
        {   o.SignIn.RequireConfirmedEmail = true;
            o.Password.RequiredLength = 12;
            o.Password.RequireNonAlphanumeric = true;
        })
          .AddEntityFrameworkStores<AppDbContext>().AddDefaultTokenProviders();

        services.AddOptions<JwtOptions>().BindConfiguration(JwtOptions.SectionName).Validate(x => x.SigningKey.Length >= 32, "Jwt:SigningKey must be at least 32 characters.").ValidateOnStart();
     
        services.AddScoped<IIdentityService, IdentityService>();
        services.AddSingleton<IJwtProvider, JwtProvider>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        return services;
    }
}
