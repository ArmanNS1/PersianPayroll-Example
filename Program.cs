using PersianDateTimeHelper.Extensions;
using PersianPayroll.Services;

var builder = WebApplication.CreateBuilder(args);

// PersianDateTimeHelper DI
builder.Services.AddPersianDateTimeHelper(cfg =>
{
    cfg.WorkStartTime       = new TimeSpan(8, 0, 0);   // 08:00
    cfg.WorkEndTime         = new TimeSpan(17, 0, 0);  // 17:00
    cfg.BreakDuration       = new TimeSpan(1, 0, 0);   // 1 hour lunch
    cfg.OfficialDailyHours  = 8.0;
    cfg.OvertimeRateWeekday = 1.4;                      // Iranian labour law
    cfg.OvertimeRateHoliday = 1.4;
});

// App services
builder.Services.AddScoped<PayrollCalculatorService>();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title       = "Persian Payroll API",
        Version     = "v1",
        Description = "Payroll calculator powered by PersianDateTimeHelper"
    });
});

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();

app.Run();
