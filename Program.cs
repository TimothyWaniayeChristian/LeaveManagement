using LeaveManagement.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Connection string - change password to match your Docker SA password
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                       ?? "Server=localhost,1433;Database=LeaveManagementDB;User Id=sa;Password=YourStrong!Passw0rd;";

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// Identity: uses ApplicationUser and stores identity info in the same DB
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 6;
    // keep other options simple for dev
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.AddControllersWithViews();

// Swagger for API docs/testing
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Dev helpers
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

// === Ensure DB exists and seed a simple HR user & roles (DEV only) ===
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var db = services.GetRequiredService<ApplicationDbContext>();
    db.Database.Migrate(); // create/migrate DB (requires Microsoft.EntityFrameworkCore.Tools at dev time)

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
