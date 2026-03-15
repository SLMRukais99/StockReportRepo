using PosStockApi.Services;
using QuestPDF.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

QuestPDF.Settings.License = LicenseType.Community;

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "POS Stock Report API", Version = "v1" });
});

// FIX: explicitly allow localhost:3000 (React dev server)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
        policy
            .WithOrigins(
                "http://localhost:3000",
                "https://localhost:3000",
                "http://localhost:3001",
                 "https://localhost:5065",
                "http://localhost:5173"  // Vite dev server (just in case)
            )
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials());
});

builder.Services.AddScoped<ISqliteReportService, SqliteReportService>();
builder.Services.AddScoped<IGoogleDriveService, GoogleDriveService>();

builder.Services.AddScoped<IPdfReportService, PdfReportService>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

// IMPORTANT: UseCors must come BEFORE UseAuthorization and MapControllers
app.UseCors("AllowAll");
app.UseAuthorization();
app.MapControllers();

app.Run();