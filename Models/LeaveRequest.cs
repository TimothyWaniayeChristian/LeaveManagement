using LeaveManagement.Data;

namespace LeaveManagement.Models;

public class LeaveRequest
{
    public int Id { get; set; }

    // Foreign key to Employee
    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }

    // Calculated number of working days (weekends excluded)
    public int NumberOfDays { get; set; }

    public string Reason { get; set; } = default!;
    public string Status { get; set; } = "Pending"; // Pending / Approved / Rejected

    public DateTime RequestDate { get; set; } = DateTime.UtcNow;
}