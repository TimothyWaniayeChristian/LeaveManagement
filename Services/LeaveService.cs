using LeaveManagement.Data;
using LeaveManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace LeaveManagement.Services;

public class LeaveService
{
    private readonly ApplicationDbContext _db;

    public LeaveService(ApplicationDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Calculates the number of working days between two dates (excludes weekends).
    /// </summary>
    public int CalculateLeaveDays(DateTime start, DateTime end)
    {
        if (end < start) return 0;

        int days = 0;
        for (var d = start.Date; d <= end.Date; d = d.AddDays(1))
        {
            if (d.DayOfWeek != DayOfWeek.Saturday && d.DayOfWeek != DayOfWeek.Sunday)
                days++;
        }
        return days;
    }

    /// <summary>
    /// Validates a new leave request.
    /// Returns null if OK, otherwise returns an error message string.
    /// </summary>
    public async Task<string?> ValidateNewLeaveAsync(LeaveRequest request)
    {
        // 1️⃣ No self-overlapping leave
        bool selfOverlap = await _db.LeaveRequests
            .Where(l => l.EmployeeId == request.EmployeeId && l.Status != "Denied")
            .AnyAsync(l => !(request.EndDate < l.StartDate || request.StartDate > l.EndDate));

        if (selfOverlap)
            return "You already have a leave that overlaps with this period.";

        // 2️⃣ No departmental overlap (other employees in same department)
        var employee = await _db.Employees.FindAsync(request.EmployeeId);
        if (employee == null) return "Employee not found.";

        bool deptOverlap = await _db.LeaveRequests
            .Where(l => l.EmployeeId != request.EmployeeId && l.Status == "Approved")
            .Include(l => l.Employee)
            .AnyAsync(l => l.Employee != null &&
                           l.Employee.Department == employee.Department &&
                           !(request.EndDate < l.StartDate || request.StartDate > l.EndDate));

        if (deptOverlap)
            return "Another employee in your department has approved leave that overlaps this period.";

        // 3️⃣ One-month cooldown
        var lastLeave = await _db.LeaveRequests
            .Where(l => l.EmployeeId == request.EmployeeId)
            .OrderByDescending(l => l.EndDate)
            .FirstOrDefaultAsync();

        if (lastLeave != null)
        {
            var minStart = lastLeave.EndDate.AddMonths(1);
            if (request.StartDate < minStart)
                return "You must wait at least one month after your previous leave before starting a new leave.";
        }

        // 4️⃣ Entitlement check
        int requestedDays = CalculateLeaveDays(request.StartDate, request.EndDate);
        int entitlement = employee.EmployeeType == "Manager" ? 30 : 21;

        if (requestedDays > entitlement)
            return $"Requested leave days ({requestedDays}) exceed your entitlement ({entitlement}).";

        // ✅ All rules passed
        request.NumberOfDays = requestedDays;
        return null;
    }
}
