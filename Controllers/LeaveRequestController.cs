using ClosedXML.Excel;
using LeaveManagement.Data;
using LeaveManagement.Models;
using LeaveManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace LeaveManagement.Controllers;

[Authorize]
public class LeaveRequestController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly LeaveService _leaveService;

    public LeaveRequestController(ApplicationDbContext db, LeaveService leaveService)
    {
        _db = db;
        _leaveService = leaveService;
    }

    // List all leave requests (HR view)
    public IActionResult Index()
    {
        var leaves = _db.LeaveRequests
            .Include(l => l.Employee)
            .OrderByDescending(l => l.RequestDate)
            .ToList();
        return View(leaves);
    }

    [HttpGet]
    public IActionResult Create()
    {
        ViewBag.Employees = _db.Employees.ToList();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Create(LeaveRequest model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Employees = _db.Employees.ToList();
            return View(model);
        }

        var validationError = await _leaveService.ValidateNewLeaveAsync(model);
        if (validationError != null)
        {
            ModelState.AddModelError(string.Empty, validationError);
            ViewBag.Employees = _db.Employees.ToList();
            return View(model);
        }

        model.Status = "Pending";
        _db.LeaveRequests.Add(model);
        await _db.SaveChangesAsync();

        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Approve(int id)
    {
        var leave = _db.LeaveRequests.Find(id);
        if (leave == null) return NotFound();
        leave.Status = "Approved";
        _db.SaveChanges();
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Deny(int id)
    {
        var leave = _db.LeaveRequests.Find(id);
        if (leave == null) return NotFound();
        leave.Status = "Denied";
        _db.SaveChanges();
        return RedirectToAction("Index");
    }

    // Export Excel
    [HttpGet]
    public IActionResult ExportExcel()
    {
        var leaves = _db.LeaveRequests.Include(l => l.Employee).ToList();
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("LeaveRequests");
        ws.Cell(1, 1).Value = "Employee";
        ws.Cell(1, 2).Value = "Department";
        ws.Cell(1, 3).Value = "StartDate";
        ws.Cell(1, 4).Value = "EndDate";
        ws.Cell(1, 5).Value = "Days";
        ws.Cell(1, 6).Value = "Reason";
        ws.Cell(1, 7).Value = "Status";

        int r = 2;
        foreach (var l in leaves)
        {
            ws.Cell(r, 1).Value = l.Employee?.FirstName + " " + l.Employee?.LastName;
            ws.Cell(r, 2).Value = l.Employee?.Department;
            ws.Cell(r, 3).Value = l.StartDate.ToShortDateString();
            ws.Cell(r, 4).Value = l.EndDate.ToShortDateString();
            ws.Cell(r, 5).Value = l.NumberOfDays;
            ws.Cell(r, 6).Value = l.Reason;
            ws.Cell(r, 7).Value = l.Status;
            r++;
        }

        using var stream = new MemoryStream();
        wb.SaveAs(stream);
        stream.Seek(0, SeekOrigin.Begin);
        return File(stream.ToArray(),
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    "leaves.xlsx");
    }

    // Export PDF
    [HttpGet]
    public IActionResult ExportPdf()
    {
        var leaves = _db.LeaveRequests.Include(l => l.Employee).ToList();

        byte[] pdf = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(20);
                page.Content().Column(col =>
                {
                    col.Item().Text("Leave Requests").FontSize(20).Bold();
                    col.Item().LineHorizontal(1);

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                        });

                        table.Header(header =>
                        {
                            header.Cell().Element(CellStyle).Text("Employee");
                            header.Cell().Element(CellStyle).Text("Department");
                            header.Cell().Element(CellStyle).Text("Dates");
                            header.Cell().Element(CellStyle).Text("Days / Status");
                        });

                        foreach (var l in leaves)
                        {
                            table.Cell().Element(CellStyle).Text(l.Employee?.FirstName + " " + l.Employee?.LastName);
                            table.Cell().Element(CellStyle).Text(l.Employee?.Department);
                            table.Cell().Element(CellStyle).Text($"{l.StartDate:d} - {l.EndDate:d}");
                            table.Cell().Element(CellStyle).Text($"{l.NumberOfDays} / {l.Status}");
                        }

                        static IContainer CellStyle(IContainer c) => c.Padding(5).Border(1).BorderColor(Colors.Grey.Lighten2);
                    });
                });
            });
        }).GeneratePdf();

        return File(pdf, "application/pdf", "leaves.pdf");
    }
}
