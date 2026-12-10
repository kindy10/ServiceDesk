using Microsoft.EntityFrameworkCore;
using ServiceDesk.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using ServiceDesk.Infrastructure.Identity;

namespace ServiceDesk.Web
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllersWithViews();

            //Register SQL Server DbContext using the connection string from User Secrets 
            builder.Services.AddDbContext<AppDbContext>(options =>
                 options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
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
            app.UseAuthentication(); //Must come before UseAuthorization

            app.UseAuthorization();

            app.MapStaticAssets();
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.Run();
        }
    }
}
