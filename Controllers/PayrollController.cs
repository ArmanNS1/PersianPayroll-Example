using Microsoft.AspNetCore.Mvc;
using PersianPayroll.Models;
using PersianPayroll.Services;

namespace PersianPayroll.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class PayrollController(PayrollCalculatorService payroll) : ControllerBase
{
    private readonly PayrollCalculatorService _payroll = payroll;

    /// <summary>
    /// Calculate full monthly payroll for an employee.
    /// Provide attendance records (date + hours worked each day).
    /// </summary>
    [HttpPost("monthly")]
    public ActionResult<MonthPayrollResponse> CalculateMonthly([FromBody] MonthPayrollRequest request)
    {
        if (request.JalaliMonth < 1 || request.JalaliMonth > 12)
            return BadRequest("JalaliMonth must be 1–12.");

        var result = _payroll.CalculateMonthlyPayroll(request);
        return Ok(result);
    }

    /// <summary>
    /// Get full calendar information for a specific date.
    /// </summary>
    [HttpGet("day")]
    public ActionResult<CalendarDayResponse> GetDayInfo([FromQuery] DateTime date)
        => Ok(_payroll.GetDayInfo(date));

    /// <summary>
    /// Count working days and non-working days between two dates.
    /// </summary>
    [HttpGet("workdays")]
    public ActionResult<WorkdayCountResponse> GetWorkdayCount(
        [FromQuery] DateTime from,
        [FromQuery] DateTime to)
    {
        if (from > to) return BadRequest("'from' must be before 'to'.");
        return Ok(_payroll.GetWorkdayCount(from, to));
    }

    /// <summary>
    /// Get the next public holiday from a given date.
    /// </summary>
    [HttpGet("next-holiday")]
    public ActionResult<NextHolidayResponse> GetNextHoliday([FromQuery] DateTime? from)
    {
        var result = _payroll.GetNextHoliday(from ?? DateTime.Today);
        if (result is null) return NotFound("No upcoming holiday found.");
        return Ok(result);
    }

    /// <summary>
    /// Get the previous public holiday before a given date.
    /// </summary>
    [HttpGet("previous-holiday")]
    public ActionResult<NextHolidayResponse> GetPreviousHoliday([FromQuery] DateTime? from)
    {
        var result = _payroll.GetPreviousHoliday(from ?? DateTime.Today);
        if (result is null) return NotFound("No previous holiday found.");
        return Ok(result);
    }

    /// <summary>
    /// Get a full year summary — workdays, holidays, scheduled hours, month-by-month breakdown.
    /// </summary>
    [HttpGet("year-summary/{jalaliYear}")]
    public ActionResult<YearSummaryResponse> GetYearSummary(int jalaliYear)
        => Ok(_payroll.GetYearSummary(jalaliYear));1

    /// <summary>
    /// List all public holidays in a Jalali year or month.
    /// Omit jalaliMonth to get the full year.
    /// </summary>
    [HttpGet("holidays/{jalaliYear}")]
    public ActionResult<List<HolidayInfo>> GetHolidays(int jalaliYear, [FromQuery] int? jalaliMonth)
        => Ok(_payroll.GetHolidays(jalaliYear, jalaliMonth));
}
