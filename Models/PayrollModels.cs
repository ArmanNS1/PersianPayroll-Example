namespace PersianPayroll.Models;

// Requests

public record MonthPayrollRequest(
    int EmployeeId,
    string FullName,
    int JalaliYear,
    int JalaliMonth,
    double HourlyRate,
    List<DailyAttendance> Attendance
);

public record DailyAttendance(
    DateTime Date,
    double HoursWorked  // actual hours worked that day (0 = absent)
);

public record HolidayQueryRequest(
    int JalaliYear,
    int? JalaliMonth = null    // null = whole year
);

public record WorkdayCountRequest(
    DateTime From,
    DateTime To
);

// Responses

public record MonthPayrollResponse(
    int EmployeeId,
    string FullName,
    int JalaliYear,
    int JalaliMonth,
    string MonthNameFa,
    string MonthNameEn,
    int TotalWorkdaysInMonth,
    int TotalNonWorkingDaysInMonth,
    int DaysPresent,
    int DaysAbsent,
    double TotalRegularHours,
    double TotalOvertimeHours,
    double TotalEffectiveHours,
    double HourlyRate,
    double RegularPay,
    double OvertimePay,
    double GrossPay,
    List<DayPayrollDetail> DailyBreakdown,
    HolidaySummary HolidaySummary
);

public record DayPayrollDetail(
    string PersianDate,
    string DayNameFa,
    bool IsPublicHoliday,
    bool IsWeekend,
    string? HolidayName,
    double HoursWorked,
    double RegularHours,
    double OvertimeHours,
    double OvertimeRate,
    double EffectiveHours,
    double DayPay
);

public record HolidaySummary(
    int PublicHolidayCount,
    int WeekendCount,
    List<HolidayInfo> PublicHolidays
);

public record HolidayInfo(
    string PersianDate,
    string TitleFa,
    string TitleEn,
    string Type
);

public record CalendarDayResponse(
    string PersianDate,
    string GregorianDate,
    string DayNameFa,
    bool IsWorkday,
    bool IsPublicHoliday,
    bool IsWeekend,
    string? HolidayName,
    double ScheduledWorkHours,
    string? WorkStartTime,
    string? WorkEndTime
);

public record WorkdayCountResponse(
    string From,
    string To,
    int TotalDays,
    int WorkdayCount,
    int NonWorkingDays
);

public record NextHolidayResponse(
    string PersianDate,
    string GregorianDate,
    string TitleFa,
    string TitleEn,
    string Type,
    int DaysFromNow
);

public record YearSummaryResponse(
    int JalaliYear,
    bool IsLeapYear,
    int TotalDays,
    int WorkdayCount,
    int NonWorkingDays,
    int PublicHolidayCount,
    int WeekendCount,
    double TotalScheduledWorkHours,
    List<MonthSummary> Months
);

public record MonthSummary(
    int Month,
    string MonthNameFa,
    string MonthNameEn,
    int DaysInMonth,
    int WorkdayCount,
    int NonWorkingDays,
    int PublicHolidayCount,
    double ScheduledWorkHours
);
