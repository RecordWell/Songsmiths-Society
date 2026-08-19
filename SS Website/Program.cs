using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.EntityFrameworkCore;
using SS_Website.Areas.Identity.Data;
using SS_Website.Models;
using SS_Website.Services;
using SS_Website.ViewComponents;
using System.Diagnostics;
using System.Net.Http.Headers;
var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("SS_WebsiteContextConnection") ?? throw new InvalidOperationException("Connection string 'SS_WebsiteContextConnection' not found.");;

async Task SeedRolesAsync(IServiceProvider services)
{
    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

    string[] roles = { "Admin", "Moderator", "User" };

    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            await roleManager.CreateAsync(new IdentityRole(role));
        }
    }
} // This method seeds the database with default roles (Admin, Moderator, User) if they do not already exist. It uses the RoleManager service to check for existing roles and create them as needed.

async Task SeedTagsAsync(IServiceProvider services)
{
    var context = services.GetRequiredService<ApplicationDbContext>();

    var defaultTags = new List<string>
    {
        "General Discussion",
        "Help and Support",
        "Announcement",
        "Suggestions",
        "Others"
    };

    foreach (var tagName in defaultTags)
    {
        if (!context.Tags.Any(t => t.Name == tagName))
        {
            context.Tags.Add(new TagModel { Name = tagName });
        }
    }

    await context.SaveChangesAsync();
} // This method seeds the database with default tags if they do not already exist. It checks the Tags DbSet in the ApplicationDbContext for existing tags and adds any missing ones before saving changes to the database.

async Task SeedUserAsync(IServiceProvider services, IConfiguration configuration)
{
    // Get the required Identity services
    var userManager = services.GetRequiredService<UserManager<SS_WebsiteUser>>();
    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

    string adminEmail = configuration["SeedData:adminEmail"] ?? throw new InvalidOperationException("Admin email not found.");
    string adminUsername = configuration["SeedData:adminUsername"] ?? throw new InvalidOperationException("Admin username not found.");
    string adminPassword = configuration["SeedData:adminPassword"] ?? throw new InvalidOperationException("Admin password not found.");

    // Check if the admin user already exists to prevent duplication
    var existingUserEmail = await userManager.FindByEmailAsync(adminEmail);
    var existingUserName = await userManager.FindByNameAsync(adminUsername);
    if (existingUserEmail == null && existingUserName == null)
    {
        // Create the user instance with your custom properties
        var adminUser = new SS_WebsiteUser
        {
            DisplayName = "User",
            JoinDate = new DateTime(2005,12,11,5,25,10),
            PostCount = 0,
            ReplyCount = 0,
            Description = "Auto generated account",
            Reputation = 0,
            ProfileUrl = "/assets/images/avatars/Anonymous.png",
            MemberTitle = "2026",
            UserName = adminUsername,
            NormalizedUserName = adminUsername.ToUpper(),
            Email = adminEmail, 
            NormalizedEmail = adminEmail.ToUpper(),
            EmailConfirmed = true,
        };

        var createResult = await userManager.CreateAsync(adminUser, adminPassword);

        if (createResult.Succeeded)
        {
            // Ensure the Admin role exists before assigning it
            if (await roleManager.RoleExistsAsync("Admin"))
            {
                await userManager.AddToRoleAsync(adminUser, "Admin");
            }
        }
    }
}

builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connectionString)); // This line registers the ApplicationDbContext with the dependency injection container and configures it to use SQL Server with the specified connection string. This allows the application to interact with the database using Entity Framework Core.

builder.Services.AddDefaultIdentity<SS_WebsiteUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = true; // Set to true after email confirmation implementtation. This will require users to confirm their email address before logging in.
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>(); // This line sets up ASP.NET Core Identity with the custom user class SS_WebsiteUser, enables role management with IdentityRole, and configures it to use Entity Framework Core for storing identity data in the ApplicationDbContext.

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Login";
    options.AccessDeniedPath = "/AccessDenied";
}); // This configures the application cookie settings for authentication. It sets the LoginPath to "/Identity/Account/Login" and AccessDeniedPath to "/AccessDenied", which means that if an unauthenticated user tries to access a protected resource, they will be redirected to the login page, and if an authenticated user tries to access a resource they don't have permission for, they will be redirected to the AccessDenied page.

builder.Services.Configure<IdentityOptions>(options =>
{
    options.User.RequireUniqueEmail = true;
}); // This configures the Identity options to require unique email addresses for user accounts. This means that no two users can register with the same email address.

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AuthenticatedOnly", policy =>
        policy.RequireAuthenticatedUser());
});

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<BanCheckFilter>();
});

builder.Services.AddTransient<IEmailSender, EmailSender>();
builder.Services.AddScoped<ColorComponent>();
builder.Services.AddScoped<NotificationService>();

#region AI Chatbot

// Register a dedicated HTTP client factory named "GroqClient" into the web app's dependencies.
builder.Services.AddHttpClient("GroqClient", client =>
{
    // Groq's standard endpoint configuration
    client.BaseAddress = new Uri("https://api.groq.com/openai/v1/");

    var apiKey = builder.Configuration["Groq:ApiKey"];

    // Authenticate using the secret API Key you copied from your dashboard
    client.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", apiKey);

    client.DefaultRequestHeaders.Accept.Add(
        new MediaTypeWithQualityHeaderValue("application/json"));
});
#endregion

// Add services to the container.
builder.Services.AddRazorPages();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(20); // Session expires after 20 mins of inactivity
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await SeedRolesAsync(scope.ServiceProvider);
    await SeedTagsAsync(scope.ServiceProvider); 
    await SeedUserAsync(scope.ServiceProvider, app.Configuration);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseSession();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.MapGet("/api/users/search", async (string query, UserManager<SS_WebsiteUser> userManager) =>
{
    if (string.IsNullOrWhiteSpace(query))
    {
        return Results.Ok(Array.Empty<object>());
    }

    var matchedUsers = await userManager.Users
        .Where(u => !u.IsBanned && u.UserName != null && (u.DisplayName.Contains(query) || u.UserName.Contains(query)))
        .Take(5)
        .Select(u => new { u.UserName, u.DisplayName })
        .ToListAsync();

    return Results.Ok(matchedUsers);
}); // This API endpoint is for the mention dropdown in the topic/reply editor. When the user types @ followed by some characters, the frontend will call this API to get a list of matching users to display in the dropdown for mentions.

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    db.Database.Migrate();
}

app.Run();
