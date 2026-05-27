using PersianDateTimeHelper.Extensions;
using PersianDateTimeHelper.Services;
using PersianPayroll.Models;

namespace PersianPayroll.Services;

/// <summary>
/// Payroll calculator service that exercises every feature of PersianDateTimeHelper.
/// </summary>
public class PayrollCalculatorService
{
    private readonly PersianHolidayService _holidays;
    private readonly PersianWorkCalculator _work;

    public PayrollCalculatorService(
        PersianHolidayService holidays,
        PersianWorkCalculator work)
    {
        _holidays = holidays;
        _work     = work;
    }

    // ── Monthly payroll ───────────────────────────────────────────────────────

    public MonthPayrollResponse CalculateMonthlyPayroll(MonthPayrollRequest request)
    {
        var (first, last) = PersianCalendarHelper.MonthRange(request.JalaliYear, request.JalaliMonth);

        // Get the full month schedule from the package
        var schedule = _work.GetSchedule(request.JalaliYear, request.JalaliMonth);

        // Get all public holidays in this month using GetHolidays(year, month)
        var publicHolidays = _holidays.GetHolidays(request.JalaliYear, request.JalaliMonth);

        // Build a lookup from the employee's attendance records
        var attendanceLookup = request.Attendance
            .ToDictionary(a => a.Date.Date, a => a.HoursWorked);

        var dailyDetails = new List<DayPayrollDetail>();
        double totalRegular   = 0;
        double totalOvertime  = 0;
        double totalEffective = 0;
        int    daysPresent    = 0;
        int    weekendCount   = 0;

        foreach (var day in schedule)
        {
            double hoursWorked = attendanceLookup.TryGetValue(day.Date, out var h) ? h : 0;

            // Use GetDaySummary with actual hours to get full breakdown
            var summary = _work.GetDaySummary(day.Date, hoursWorked);

            if (summary.IsWeekend) weekendCount++;
            if (hoursWorked > 0)   daysPresent++;

            totalRegular   += summary.RegularHours;
            totalOvertime  += summary.OvertimeHours;
            totalEffective += summary.EffectiveHours;

            // Pay = regular hours * rate + overtime hours * rate * overtimeRate
            double dayPay = (summary.RegularHours * request.HourlyRate)
                          + (summary.OvertimeHours * request.HourlyRate * summary.OvertimeRate);

            dailyDetails.Add(new DayPayrollDetail(
                PersianDate:    summary.PersianDate,
                DayNameFa:      summary.DayNameFa,
                IsPublicHoliday: summary.IsPublicHoliday,
                IsWeekend:      summary.IsWeekend,
                HolidayName:    summary.HolidayName,
                HoursWorked:    hoursWorked,
                RegularHours:   summary.RegularHours,
                OvertimeHours:  summary.OvertimeHours,
                OvertimeRate:   summary.OvertimeRate,
                EffectiveHours: summary.EffectiveHours,
                DayPay:         Math.Round(dayPay, 0)
            ));
        }

        // CountWorkdays(year, month) and CountNonWorkingDays(year, month)
        int workdaysInMonth    = _holidays.CountWorkdays(request.JalaliYear, request.JalaliMonth);
        int nonWorkingInMonth  = _holidays.CountNonWorkingDays(request.JalaliYear, request.JalaliMonth);
        int daysAbsent         = workdaysInMonth - daysPresent;

        double regularPay  = totalRegular  * request.HourlyRate;
        double overtimePay = totalOvertime * request.HourlyRate * _work.Config.OvertimeRateWeekday;
        double grossPay    = regularPay + overtimePay;

        // Build holiday summary using GetHolidays(year, month)
        var holidaySummary = new HolidaySummary(
            PublicHolidayCount: publicHolidays.Count,
            WeekendCount:       weekendCount,
            PublicHolidays: publicHolidays.Select(h => new HolidayInfo(
                PersianDate: $"{request.JalaliYear}/{request.JalaliMonth:D2}/{h.Day:D2}",
                TitleFa:     h.TitleFa,
                TitleEn:     h.TitleEn,
                Type:        h.Type.ToString()
            )).ToList()
        );

        return new MonthPayrollResponse(
            EmployeeId:               request.EmployeeId,
            FullName:                 request.FullName,
            JalaliYear:               request.JalaliYear,
            JalaliMonth:              request.JalaliMonth,
            MonthNameFa:              PersianCalendarHelper.MonthName(request.JalaliMonth),
            MonthNameEn:              PersianCalendarHelper.MonthNameEn(request.JalaliMonth),
            TotalWorkdaysInMonth:     workdaysInMonth,
            TotalNonWorkingDaysInMonth: nonWorkingInMonth,
            DaysPresent:              daysPresent,
            DaysAbsent:               Math.Max(0, daysAbsent),
            TotalRegularHours:        Math.Round(totalRegular,   2),
            TotalOvertimeHours:       Math.Round(totalOvertime,  2),
            TotalEffectiveHours:      Math.Round(totalEffective, 2),
            HourlyRate:               request.HourlyRate,
            RegularPay:               Math.Round(regularPay,  0),
            OvertimePay:              Math.Round(overtimePay, 0),
            GrossPay:                 Math.Round(grossPay,    0),
            DailyBreakdown:           dailyDetails,
            HolidaySummary:           holidaySummary
        );
    }

    // ── Calendar day info ─────────────────────────────────────────────────────

    public CalendarDayResponse GetDayInfo(DateTime date)
    {
        // Uses: IsWorkday, IsPublicHoliday, IsWeekend, HolidayName (extensions)
        // Plus: DailyWorkHours, WorkStartTime, WorkEndTime
        var (y, m, d) = PersianCalendarHelper.ToJalali(date);

        return new CalendarDayResponse(
            PersianDate:        PersianCalendarHelper.ToShamsi(date),
            GregorianDate:      date.ToString("yyyy-MM-dd"),
            DayNameFa:          PersianCalendarHelper.DayName(date),
            IsWorkday:          date.IsWorkday(),
            IsPublicHoliday:    date.IsPublicHoliday(),
            IsWeekend:          date.IsWeekend(),
            HolidayName:        date.HolidayName(),
            ScheduledWorkHours: _work.DailyWorkHours(date),
            WorkStartTime:      _work.WorkStartTime(date)?.ToString("HH:mm"),
            WorkEndTime:        _work.WorkEndTime(date)?.ToString("HH:mm")
        );
    }

    // ── Workday count in range ────────────────────────────────────────────────

    public WorkdayCountResponse GetWorkdayCount(DateTime from, DateTime to)
    {
        // Uses: CountWorkdays(from, to), CountNonWorkingDays via total - workdays
        int totalDays    = (to.Date - from.Date).Days + 1;
        int workdays     = _holidays.CountWorkdays(from, to);
        int nonWorking   = totalDays - workdays;

        return new WorkdayCountResponse(
            From:           PersianCalendarHelper.ToShamsi(from),
            To:             PersianCalendarHelper.ToShamsi(to),
            TotalDays:      totalDays,
            WorkdayCount:   workdays,
            NonWorkingDays: nonWorking
        );
    }

    // ── Next holiday ──────────────────────────────────────────────────────────

    public NextHolidayResponse GetNextHoliday(DateTime from)
    {
        // Uses: NextPublicHoliday
        var result = _holidays.NextPublicHoliday(from);
        if (result is null) return null;

        var (date, holiday) = result.Value;
        return new NextHolidayResponse(
            PersianDate:  PersianCalendarHelper.ToShamsi(date),
            GregorianDate: date.ToString("yyyy-MM-dd"),
            TitleFa:      holiday.TitleFa,
            TitleEn:      holiday.TitleEn,
            Type:         holiday.Type.ToString(),
            DaysFromNow:  (date.Date - from.Date).Days
        );
    }

    // ── Previous holiday ──────────────────────────────────────────────────────

    public NextHolidayResponse GetPreviousHoliday(DateTime from)
    {
        // Uses: PreviousPublicHoliday
        var result = _holidays.PreviousPublicHoliday(from);
        if (result is null) return null;

        var (date, holiday) = result.Value;
        return new NextHolidayResponse(
            PersianDate:  PersianCalendarHelper.ToShamsi(date),
            GregorianDate: date.ToString("yyyy-MM-dd"),
            TitleFa:      holiday.TitleFa,
            TitleEn:      holiday.TitleEn,
            Type:         holiday.Type.ToString(),
            DaysFromNow:  (date.Date - from.Date).Days
        );
    }

    // ── Full year summary ─────────────────────────────────────────────────────

    public YearSummaryResponse GetYearSummary(int jalaliYear)
    {
        // Uses: IsLeapYear, CountWorkdays(year), CountNonWorkingDays(year),
        //       CountPublicHolidays(year), TotalWorkHours(year),
        //       CountWorkdays(year, month), CountNonWorkingDays(year, month),
        //       CountPublicHolidays(year, month), TotalWorkHours(year, month),
        //       MonthName, MonthNameEn, DaysInMonth, YearRange

        bool isLeap   = PersianCalendarHelper.IsLeapYear(jalaliYear);
        int  totalDays = isLeap ? 366 : 365;

        var monthSummaries = Enumerable.Range(1, 12).Select(m => new MonthSummary(
            Month:              m,
            MonthNameFa:        PersianCalendarHelper.MonthName(m),
            MonthNameEn:        PersianCalendarHelper.MonthNameEn(m),
            DaysInMonth:        PersianCalendarHelper.DaysInMonth(jalaliYear, m),
            WorkdayCount:       _holidays.CountWorkdays(jalaliYear, m),
            NonWorkingDays:     _holidays.CountNonWorkingDays(jalaliYear, m),
            PublicHolidayCount: _holidays.CountPublicHolidays(jalaliYear, m),
            ScheduledWorkHours: _work.TotalWorkHours(jalaliYear, m)
        )).ToList();

        // CountNonWorkingDays broken into weekends vs public holidays
        int publicHolidays = _holidays.CountPublicHolidays(jalaliYear);
        int nonWorking     = _holidays.CountNonWorkingDays(jalaliYear);
        int weekends       = nonWorking - publicHolidays;

        return new YearSummaryResponse(
            JalaliYear:               jalaliYear,
            IsLeapYear:               isLeap,
            TotalDays:                totalDays,
            WorkdayCount:             _holidays.CountWorkdays(jalaliYear),
            NonWorkingDays:           nonWorking,
            PublicHolidayCount:       publicHolidays,
            WeekendCount:             weekends,
            TotalScheduledWorkHours:  _work.TotalWorkHours(jalaliYear),
            Months:                   monthSummaries
        );
    }

    // ── Holiday list ──────────────────────────────────────────────────────────

    public List<HolidayInfo> GetHolidays(int jalaliYear, int? jalaliMonth)
    {
        // Uses: GetHolidays(year) and GetHolidays(year, month)
        var holidays = jalaliMonth.HasValue
            ? _holidays.GetHolidays(jalaliYear, jalaliMonth.Value)
            : _holidays.GetHolidays(jalaliYear);

        return [.. holidays.Select(h => new HolidayInfo(
            PersianDate: $"{jalaliYear}/{(jalaliMonth ?? h.Month):D2}/{h.Day:D2}",
            TitleFa:     h.TitleFa,
            TitleEn:     h.TitleEn,
            Type:        h.Type.ToString()
        ))];
    }
}
