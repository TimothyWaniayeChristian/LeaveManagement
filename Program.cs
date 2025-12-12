using LeaveManagement.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Authorization;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                       ?? "Server=localhost,1433;Database=LeaveManagementDB;User Id=sa;Password=@Nabutanyi1;";

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// Identity: uses ApplicationUser and stores identity info in the same DB
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 6;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Configure login path for unauthenticated users
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
});

// Add controllers with views and global authorization
builder.Services.AddControllersWithViews(config =>
{
    // Global authorization policy: require authentication by default
    var policy = new AuthorizationPolicyBuilder()
                     .RequireAuthenticatedUser()
                     .Build();
    config.Filters.Add(new AuthorizeFilter(policy));
});

// Swagger for API docs/testing
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication(); // Identity
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Seed roles and default HR user
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var db = services.GetRequiredService<ApplicationDbContext>();
    db.Database.Migrate(); 

    var roleMgr = services.GetRequiredService<RoleManager<IdentityRole>>();
    var userMgr = services.GetRequiredService<UserManager<ApplicationUser>>();

    string[] roles = new[] { "HR", "Manager", "Staff" };
    foreach (var role in roles)
    {
        if (!await roleMgr.RoleExistsAsync(role))
            await roleMgr.CreateAsync(new IdentityRole(role));
    }

    // Create a default HR user for login if not exists.
    var hrEmail = "hr@datacare.ug";
    var hr = await userMgr.FindByEmailAsync(hrEmail);
    if (hr == null)
    {
        var hrUser = new ApplicationUser
        {
            UserName = hrEmail,
            Email = hrEmail,
            FirstName = "HR",
            LastName = "Officer",
            Department = "HR",
            EmployeeType = "Manager"
        };
        var create = await userMgr.CreateAsync(hrUser, "Hr@12345");
        if (create.Succeeded)
        {
            await userMgr.AddToRoleAsync(hrUser, "HR");
            await userMgr.AddToRoleAsync(hrUser, "Manager");
        }
    }
}

app.Run();
