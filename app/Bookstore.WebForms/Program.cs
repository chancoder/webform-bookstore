
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;
using Bookstore.WebForms.StateManagement;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authentication.Cookies;
using Newtonsoft.Json;
using System.Data.Entity;

namespace Bookstore.WebForms
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container
            builder.Services.AddControllersWithViews();

            // Add session with distributed cache
            builder.Services.AddDistributedMemoryCache();
            builder.Services.AddSession(options =>
            {
                // Get session timeout from configuration or use default
                var sessionTimeoutMinutes = builder.Configuration.GetValue<int>("Session:IdleTimeout", 30);
                options.IdleTimeout = TimeSpan.FromMinutes(sessionTimeoutMinutes);
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
                options.Cookie.Name = builder.Configuration.GetValue<string>("Session:CookieName", "ASP.NET_SessionId");
            });

            // Configure JSON serialization to use Newtonsoft.Json
            builder.Services.AddControllers().AddNewtonsoftJson(options =>
            {
                options.SerializerSettings.ReferenceLoopHandling = ReferenceLoopHandling.Ignore;
                options.SerializerSettings.NullValueHandling = NullValueHandling.Ignore;
            });

            // Configure Entity Framework 6
            // EF6 doesn't use the dependency injection container like EF Core
            // It relies on configuration in the app.config/web.config or explicitly provided connection strings
// The actual DbContext will be created when needed using the connection string

            // Configure logging
            builder.Logging.ClearProviders();
            builder.Logging.AddConsole();
            builder.Logging.AddDebug();

            // Configure globalization settings from appsettings.json
            var culture = builder.Configuration.GetValue<string>("Globalization:Culture", "en-US");
            var uiCulture = builder.Configuration.GetValue<string>("Globalization:UICulture", "en-US");

            builder.Services.Configure<RequestLocalizationOptions>(options =>
            {
                options.DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture(culture, uiCulture);
            });

            // Configure dependency injection
            ConfigureDependencyInjection(builder.Services);

            // Configure authentication
            ConfigureAuthentication(builder.Services);

            var app = builder.Build();

            // Configure the HTTP request pipeline
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();
            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseSession();

            // Use request localization
            app.UseRequestLocalization();

            // Run startup tasks
            using (var scope = app.Services.CreateScope())
            {
                var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
                try
                {
                    logger.LogInformation("WebForms application starting up");

                    // Run dependency injection integration tests
                    var testsPass = DependencyInjectionIntegrationTest.RunTests();
                    if (testsPass)
                    {
                        logger.LogInformation("Dependency injection integration tests passed during application startup");
                    }
                    else
                    {
                        logger.LogError("Dependency injection integration tests failed during application startup");
                    }

                    logger.LogInformation("WebForms application startup completed successfully");
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error during WebForms application startup");
                    throw;
                }
            }

            app.UseAntiforgery();
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            // Map custom error endpoints
            app.MapGet("/NotFound", async context =>
            {
                context.Response.StatusCode = 404;
                await context.Response.WriteAsync("The requested resource was not found.");
            });

            app.MapGet("/Unauthorized", async context =>
            {
                context.Response.StatusCode = 403;
                await context.Response.WriteAsync("You are not authorized to access this resource.");
            });

            app.MapGet("/Error", async context =>
            {
                context.Response.StatusCode = 500;
                await context.Response.WriteAsync("An error occurred while processing your request.");
            });

            // Handle specific error types
            app.Use(async (context, next) =>
            {
                try
                {
                    await next();
                }
                catch (Exception ex)
                {
                    var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();

                    // Handle HTTP exceptions specifically
                    if (ex is BadHttpRequestException httpException)
                    {
                        var statusCode = httpException.StatusCode;

                        switch (statusCode)
                        {
                            case 404:
                                logger.LogWarning("404 Not Found: {RequestUrl}", context.Request.Path);
                                context.Response.Redirect("/NotFound");
                                return;
                            case 403:
                                logger.LogWarning("403 Forbidden: {RequestUrl}", context.Request.Path);
                                context.Response.Redirect("/Unauthorized");
                                return;
                            case 500:
                                logger.LogError("500 Internal Server Error: {RequestUrl}", context.Request.Path);
                                break;
                        }
                    }

                    // Handle security-related exceptions
                    if (ex is UnauthorizedAccessException ||
                        ex is System.Security.SecurityException)
                    {
                        logger.LogWarning(ex, "Security exception occurred");
                        context.Response.Redirect("/Unauthorized");
                        return;
                    }

                    // Handle database-related exceptions
                    if (ex.GetType().Name.Contains("Sql") ||
                        ex.GetType().Name.Contains("Database") ||
                        ex.GetType().Name.Contains("Entity"))
                    {
                        logger.LogError(ex, "Database-related error occurred");
                        // Could redirect to a specific database error page if needed
                    }

                    // Handle AWS service exceptions
                    if (ex.GetType().Namespace?.StartsWith("Amazon") == true)
                    {
                        logger.LogError(ex, "AWS service error occurred");
                        // Could implement specific AWS error handling
                    }

                    // Default error handling
                    logger.LogError(ex, "An unhandled exception occurred");
                    context.Response.Redirect("/Error");
                }
            });

            await app.RunAsync();
        }

        /// <summary>
        /// Configure dependency injection
        /// </summary>
        private static void ConfigureDependencyInjection(IServiceCollection services)
        {
            // Add your service registrations here
        }

        /// <summary>
        /// Configure authentication
        /// </summary>
        private static void ConfigureAuthentication(IServiceCollection services)
        {
            // Configure authentication based on settings
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                options.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            })
            .AddCookie(options =>
            {
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
                options.LoginPath = "/Account/Login";
                options.LogoutPath = "/Account/Logout";
                options.AccessDeniedPath = "/Unauthorized";
            });
        }
    }
}
