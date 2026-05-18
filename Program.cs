using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Niezken.Data;
using Niezken.Models;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Home/Login"; // Redirect users to this path when not logged in
    });


builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));


builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages(); // Needed for Razor Pages like Identity or custom pages

var app = builder.Build();


if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error"); // Custom error page
    app.UseHsts(); // Adds HTTP Strict Transport Security
}

app.UseHttpsRedirection(); // Redirect HTTP requests to HTTPS
app.UseStaticFiles();      // Serve static files (CSS, JS, images)
app.UseRouting();          // Enable routing middleware
app.UseAuthentication();   // Enable authentication middleware
app.UseAuthorization();    // Enable authorization middleware


app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages(); // Required for Razor Pages routes


using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    // Check if any admin exists
    if (!context.Users.Any(u => u.Role == "Admin"))
    {
        var hasher = new PasswordHasher<User>();

        var admin = new User
        {
            FirstName = "System",
            LastName = "Administrator",
            Email = "admin@niezken.com",
            Role = "Admin",
            IsActive = true
        };

        // Hash the password before storing it
        admin.PasswordHash = hasher.HashPassword(admin, "Admin123!");

        context.Users.Add(admin);
        context.SaveChanges(); // Commit to database
    }
}

app.Run(); // Run the web application