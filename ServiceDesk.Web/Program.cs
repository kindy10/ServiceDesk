using Microsoft.EntityFrameworkCore;
using ServiceDesk.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using ServiceDesk.Infrastructure.Identity;
using ServiceDesk.Core.Constants;
using ServiceDesk.Core.Interfaces;
using ServiceDesk.Infrastructure.Services;
using ServiceDesk.Infrastructure.Data.Interceptors;
using ServiceDesk.Web.Services;

namespace ServiceDesk.Web
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllersWithViews();

            // Lets services read the current HTTP request (used to find the signed-in user).
            builder.Services.AddHttpContextAccessor();

            // Current user and audit interceptor are Scoped, matching AppDbContext's lifetime.
            builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
            builder.Services.AddScoped<AuditSaveChangesInterceptor>();

            // Register the AnalyticsService for dashboard metrics aggregation
            builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();

            //Register SQL Server DbContext using the connection string from User Secrets
            // and attach the audit interceptor so ticket changes are recorded automatically.
            builder.Services.AddDbContext<AppDbContext>((serviceProvider, options) =>
                 options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
                        .AddInterceptors(serviceProvider.GetRequiredService<AuditSaveChangesInterceptor>())
             );

            //Register ASP.NET Core Identity with ApplicationUser and Roles backed by AppDbContext
            builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequiredLength = 6;
                options.User.RequireUniqueEmail = true;

            })
                .AddEntityFrameworkStores<AppDbContext>()
                .AddDefaultTokenProviders();

            //Tell ASP.NET Core where to send users when they need to log in or don't have access to a page
            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = "/Account/Login";
                options.LogoutPath = "/Account/Logout";
                options.AccessDeniedPath = "/Account/AccessDenied";
                options.SlidingExpiration = true;
                options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
                options.Cookie.HttpOnly = true; //Helps protect the login cookie from JavaScript access
            });

            //Register role-based acces policies used by [Authorize(Policy= ....)] 
            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(AppPolicies.AdminOnly, policy => policy.RequireRole(AppRoles.Admin));
                options.AddPolicy(AppPolicies.AgentOrAdmin, policy => policy.RequireRole(AppRoles.Admin, AppRoles.Agent ));
                options.AddPolicy(AppPolicies.AuthenticatedUser, policy => policy.RequireAuthenticatedUser());
            });
            // Register core ticketing and private local file-storage services
            builder.Services.AddScoped<ITicketService, TicketService>();
            builder.Services.AddScoped<IFileStorageService>(_ =>
            {
                var uploadsPath = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "Uploads");
                return new LocalFileStorageService(uploadsPath);
            });
            var app = builder.Build();

            //Seed starter roles , demo users, categories, SLA policies and sample tickets in development
            if (app.Environment.IsDevelopment())
            {
                await DbSeeder.SeedAsync(app.Services);
            }

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseRouting();

            //Authentication & Authorization
            app.UseAuthentication(); //Must come before  Authorization

            app.UseAuthorization();

            app.MapStaticAssets();

            //Enable ASP.NET Core Areas(e.g., /Admin/Dashboard, /Admin/Categories)
            //Must be registered before the default route
            app.MapControllerRoute(
                name: "areas",
                pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.Run();
        }
    }
}
