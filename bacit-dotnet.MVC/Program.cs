using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;


using bacit_dotnet.MVC.Repositories;
using MySqlConnector;
using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore;

using bacit_dotnet.MVC.DataAccess;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.EntityFrameworkCore;

namespace bacit_dotnet.MVC
{
    
    public class Program
    {
        /// <summary>
        /// The main entry point of the application.
        /// </summary>
        public static void Main(string[] args)
        {
            // Initialize the WebApplication builder
            var builder = WebApplication.CreateBuilder(args);
            // Configures the Kestrel web server to not include the server header in HTTP responses. 
            builder.WebHost.ConfigureKestrel(x => x.AddServerHeader = false);
            
            // Add MVC controllers with views and configure anti-forgery measures
            builder.Services.AddControllersWithViews(options =>
            {
                options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
            });

            // Registering various services with dependency injection container
            builder.Services.AddTransient<IServiceFormRepository, ServiceFormRepository>(); 
            builder.Services.AddTransient<ICheckListRepository, CheckListRepository>();
            builder.Services.AddTransient<IUserRepository, InMemoryUserRepository>();
            builder.Services.AddTransient<IUserRepository, SqlUserRepository>();
            builder.Services.AddTransient<IUserRepository, DapperUserRepository>();
            builder.Services.AddScoped<IUserRepository, EFUserRepository>();
                
            
            // Setup data connections and authentication
            SetupDataConnections(builder);
            SetupAuthentication(builder);
            
            // Adds and configures the anti-forgery service which is used to generate anti-forgery tokens.
            builder.Services.AddAntiforgery(options => {
                options.HeaderName = "X-CSRF-TOKEN";
            });

            // Build the application
            // This step builds the application using the configurations and services defined in 'builder'.
            // 'app' will be an instance of the application that can be used to run and handle web requests.
            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                // Configures the app to use a custom error handler page located at '/Home/Error'.
                // This is where the application will redirect for any unhandled exceptions in non-Development environments.
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }
            
            // Adds custom middleware to set security-related headers in HTTP responses.
            app.Use(async (context, next) =>
            {
                context.Response.Headers.Add("X-Xss-Protection", "1");
                context.Response.Headers.Add("X-Frame-Options", "DENY");
                context.Response.Headers.Add("Referrer-Policy", "no-referrer");
                context.Response.Headers.Add("X-Content-Type-Options", "nosniff");
                context.Response.Headers.Add("Content-Security-Policy",
                    "default-src 'self'; " +
                    "img-src 'self'; " +
                    "font-src 'self' https://fonts.gstatic.com; " + // Allowing Font from Google
                    "style-src 'self' https://fonts.googleapis.com; " + // Allowing Styles from Google 
                    "script-src 'self'; " + //
                    "frame-src 'self'; " +
                    "connect-src 'self';");

                
                await next();
            });
            
            // Enables serving static files and sets up routing for the application.
            app.UseStaticFiles();
            app.UseRouting();
            
            // Configures authentication and authorization for the application.
            UseAuthentication(app);

            // Defines the default route for the application and maps the controllers.
            app.MapControllerRoute(name: "default", pattern: "{controller=Account}/{action=Login}/{id?}");
            app.MapControllers();

            SeedAdminUser(app).GetAwaiter().GetResult();

            app.Run();
        }

        /// <summary>
        /// Creates the first administrator from the AdminUser:Email and AdminUser:Password settings.
        /// Does nothing if an administrator already exists or the settings are missing.
        /// </summary>
        private static async Task SeedAdminUser(WebApplication app)
        {
            var email = app.Configuration["AdminUser:Email"];
            var password = app.Configuration["AdminUser:Password"];
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                app.Logger.LogWarning("AdminUser is not configured, so no administrator was created.");
                return;
            }

            // The database container can take a while to accept connections the first time it starts.
            const int maxAttempts = 30;
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    using var scope = app.Services.CreateScope();
                    await CreateAdminIfMissing(scope.ServiceProvider, email, password);
                    return;
                }
                catch (Exception ex) when (attempt < maxAttempts &&
                                           (ex is MySqlException || ex.InnerException is MySqlException))
                {
                    app.Logger.LogInformation("Waiting for the database ({Attempt}/{MaxAttempts})", attempt, maxAttempts);
                    await Task.Delay(TimeSpan.FromSeconds(2));
                }
            }
        }

        private static async Task CreateAdminIfMissing(IServiceProvider services, string email, string password)
        {
            var userManager = services.GetRequiredService<UserManager<IdentityUser>>();
            if ((await userManager.GetUsersInRoleAsync("Admin")).Any())
            {
                return;
            }

            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
                ThrowIfFailed(await userManager.CreateAsync(user, password));
            }

            var userRepository = services.GetRequiredService<IUserRepository>();
            if (!userRepository.GetUsers().Any(x => string.Equals(x.Email, email, StringComparison.OrdinalIgnoreCase)))
            {
                userRepository.Add(new Entities.UserEntity { Name = "Administrator", Email = email });
            }

            ThrowIfFailed(await userManager.AddToRoleAsync(user, "Admin"));
        }

        private static void ThrowIfFailed(IdentityResult result)
        {
            if (!result.Succeeded)
            {
                throw new InvalidOperationException("Could not create the administrator: " +
                    string.Join(" ", result.Errors.Select(x => x.Description)));
            }
        }

        /// <summary>
        /// Configures and sets up the data connections for the web application. To be able to connect to the database
        /// </summary>
        /// <remarks>
        /// This method is responsible for adding and configuring services related to data access.
        /// It registers data connection interfaces and configures the data context for the application.
        /// </remarks>
        private static void SetupDataConnections(WebApplicationBuilder builder)
        {   
            // Registers the ISqlConnector interface with its concrete implementation SqlConnector.
            // The service is registered with a transient lifetime, meaning a new instance will be created each time it is injected.
            builder.Services.AddTransient<ISqlConnector, SqlConnector>();
            
            // Adds and configures the DataContext for Entity Framework Core.
            // Configures the DataContext to use a MySQL database, with the connection string being retrieved from the application's configuration.
            builder.Services.AddDbContext<DataContext>(options =>
            {
                options.UseMySql(builder.Configuration.GetConnectionString("DefaultConnection"),
                    ServerVersion.AutoDetect(builder.Configuration.GetConnectionString("DefaultConnection")));
            });

        }
        
        private static void UseAuthentication(WebApplication app)
        {
            app.UseAuthentication();
            app.UseAuthorization();
        }
        
        
        private static void SetupAuthentication(WebApplicationBuilder builder)
        {
            
            builder.Services.Configure<IdentityOptions>(options =>
            {
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.AllowedForNewUsers = false;
                options.SignIn.RequireConfirmedPhoneNumber = false;
                options.SignIn.RequireConfirmedEmail = false;
                options.SignIn.RequireConfirmedAccount = false;
                options.User.RequireUniqueEmail = true;

                // Allow simple passwords while testing. Other environments keep the strict default rules.
                if (builder.Environment.IsDevelopment())
                {
                    options.Password.RequiredLength = 1;
                    options.Password.RequireDigit = false;
                    options.Password.RequireLowercase = false;
                    options.Password.RequireUppercase = false;
                    options.Password.RequireNonAlphanumeric = false;
                }
            });
            
            builder.Services
                .AddIdentityCore<IdentityUser>()
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<DataContext>()
                .AddSignInManager()
                .AddDefaultTokenProviders();
            
            builder.Services.AddAuthentication(o =>
            {
                o.DefaultScheme = IdentityConstants.ApplicationScheme;
                o.DefaultSignInScheme = IdentityConstants.ExternalScheme;

            }).AddIdentityCookies(o => { });
            
            builder.Services.AddTransient<IEmailSender, AuthMessageSender>();
        }
        
        public class AuthMessageSender : IEmailSender
        {
            
            public Task SendEmailAsync(string email, string subject, string htmlMessage)
            {
                Console.WriteLine(email);
                Console.WriteLine(subject);
                Console.WriteLine(htmlMessage);
                return Task.CompletedTask;
            }
        }
    }
}