using LeaveManagement.Data;
using LeaveManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeaveManagement.Controllers;

public class EmployeeController : Controller
{
    private readonly ApplicationDbContext _db;
    public EmployeeController(ApplicationDbContext db) => _db = db;

    public IActionResult Index()
    {
        var employees = _db.Employees.ToList();
        return View(employees);
    }

    [HttpGet]
    public IActionResult Create() => View();

    [HttpPost]
    public IActionResult Create(Employee model)
    {
        if (!ModelState.IsValid) return View(model);

        _db.Employees.Add(model);
        _db.SaveChanges();
        return RedirectToAction("Index");
    }

    [HttpGet]
    public IActionResult Details(int id)
    {
        var employee = _db.Employees
            .Include(e => e.LeaveRequests)
            .FirstOrDefault(e => e.Id == id);
        if (employee == null) return NotFound();
        return View(employee);
    }
}