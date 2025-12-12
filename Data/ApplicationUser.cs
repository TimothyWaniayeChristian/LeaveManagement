using Microsoft.AspNetCore.Identity;

namespace LeaveManagement.Data;

public class ApplicationUser : IdentityUser
{
    // Additional profile fields for our employees
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Department { get; set; }
    public string? EmployeeType { get; set; } // e.g., "Manager", "Staff", "Support."
}
