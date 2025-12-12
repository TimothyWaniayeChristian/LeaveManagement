using LeaveManagement.Data;
namespace LeaveManagement.Models;

public class Employee
{
    public int Id { get; set; }

    // Link to Identity user (ApplicationUser)
    public string ApplicationUserId { get; set; } = default!;
    public ApplicationUser? ApplicationUser { get; set; }

    // Business fields
    public string FirstName { get; set; } = default!;
    public string LastName { get; set; } = default!;
    public string Department { get; set; } = default!;
    public string EmployeeType { get; set; } = default!; // Manager, Staff, Support

    public DateTime DateOfBirth { get; set; }

    // Navigation to leave requests
    public List<LeaveRequest> LeaveRequests { get; set; } = new();
}