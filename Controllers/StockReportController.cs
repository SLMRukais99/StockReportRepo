using Microsoft.AspNetCore.Mvc;
using PosStockApi.DTOs;
using PosStockApi.Helpers;
using PosStockApi.Services;

namespace PosStockApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class StockReportController : ControllerBase
{
    private readonly ISqliteReportService _reportService;
    private readonly IGoogleDriveService _googleDrive;
 
    private readonly IPdfReportService _pdfService;
    private readonly IConfiguration _config;
    private readonly ILogger<StockReportController> _logger;

    public StockReportController(
        ISqliteReportService reportService,
        IGoogleDriveService googleDrive,
   
        IPdfReportService pdfService,
        IConfiguration config,
        ILogger<StockReportController> logger)
    {
        _reportService = reportService;
        _googleDrive = googleDrive;

        _pdfService = pdfService;
        _config = config;
        _logger = logger;
    }

    // ── GET /api/stockreport/health ────────────────────────────────────────
    [HttpGet("health")]
    public IActionResult Health() => Ok(new { status = "ok", time = DateTime.UtcNow });

    // ── POST /api/stockreport/upload ───────────────────────────────────────
    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<StockReportResponse>> UploadDb(IFormFile dbFile)
    {
        if (dbFile is null || dbFile.Length == 0)
            return BadRequest(new { error = "No file provided. Send file in form field 'dbFile'." });

        var ext = Path.GetExtension(dbFile.FileName).ToLowerInvariant();
        if (ext is not ".db" and not ".sqlite")
            return BadRequest(new { error = "Only .db or .sqlite files are accepted." });

        var tempPath = GetTempPath("upload");
        await SaveUploadedFile(dbFile, tempPath);

        try
        {
            // FIX: generate report inside try, SQLite connection closed when GenerateReport returns
            var report = _reportService.GenerateReport(tempPath, "local", dbFile.FileName);
            return Ok(report);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process uploaded file: {FileName}", dbFile.FileName);
            return StatusCode(500, new { error = "Failed to read database.", detail = ex.Message });
        }
        finally
        {
            // FIX: delete in finally — runs after SQLite is fully closed
            TryDeleteFile(tempPath);
        }
    }

    // ── GET /api/stockreport/gdrive?fileId=xxx ─────────────────────────────
    [HttpGet("gdrive")]
    public async Task<ActionResult<StockReportResponse>> FromGoogleDrive([FromQuery] string fileId)
    {
        if (string.IsNullOrWhiteSpace(fileId))
            return BadRequest(new { error = "fileId query parameter is required." });

        string? tempPath = null;
        try
        {
            tempPath = await _googleDrive.DownloadToTempAsync(fileId);

            // FIX: report fully built (SQLite closed) before we reach finally
            var report = _reportService.GenerateReport(tempPath, "gdrive", $"gdrive:{fileId}");
            return Ok(report);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Google Drive download failed for fileId: {FileId}", fileId);
            return StatusCode(500, new { error = "Failed to download from Google Drive.", detail = ex.Message });
        }
        finally
        {
            TryDeleteFile(tempPath);
        }
    }

 

    // ── POST /api/stockreport/upload/pdf ───────────────────────────────────
    [HttpPost("upload/pdf")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadDbPdf(IFormFile dbFile)
    {
        if (dbFile is null || dbFile.Length == 0)
            return BadRequest(new { error = "No file provided." });

        var tempPath = GetTempPath("upload");
        await SaveUploadedFile(dbFile, tempPath);

        try
        {
            var report = _reportService.GenerateReport(tempPath, "local", dbFile.FileName);
            // FIX: generate PDF bytes while SQLite is still open is fine —
            // but we must finish ALL work before finally deletes the file
            var pdfBytes = _pdfService.GeneratePdf(report);
            var pdfName = $"stock_report_{DateTime.Now:yyyyMMdd_HHmm}.pdf";
            return File(pdfBytes, "application/pdf", pdfName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "PDF generation failed");
            return StatusCode(500, new { error = "PDF generation failed.", detail = ex.Message });
        }
        finally
        {
            TryDeleteFile(tempPath);
        }
    }

    // ── GET /api/stockreport/gdrive/pdf?fileId=xxx ─────────────────────────
    [HttpGet("gdrive/pdf")]
    public async Task<IActionResult> FromGoogleDrivePdf([FromQuery] string fileId)
    {
        if (string.IsNullOrWhiteSpace(fileId))
            return BadRequest(new { error = "fileId is required." });

        string? tempPath = null;
        try
        {
            tempPath = await _googleDrive.DownloadToTempAsync(fileId);

            // FIX: both GenerateReport and GeneratePdf complete fully here.
            // SQLite connection is closed inside GenerateReport (using var conn).
            // pdfBytes is a byte[] in memory — no file handles left open.
            // finally block then safely deletes the temp file.
            var report = _reportService.GenerateReport(tempPath, "gdrive", $"gdrive:{fileId}");
            var pdfBytes = _pdfService.GeneratePdf(report);
            return File(pdfBytes, "application/pdf", $"stock_report_{DateTime.Now:yyyyMMdd}.pdf");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "GDrive PDF failed for: {FileId}", fileId);
            return StatusCode(500, new { error = ex.Message });
        }
        finally
        {
            // Runs after return — temp file now safely deleted
            TryDeleteFile(tempPath);
        }
    }

  

    // ── Private helpers ────────────────────────────────────────────────────
    private string GetTempPath(string prefix)
    {
        var tempDir = _config["TempFiles:Path"] ?? "temp";
        Directory.CreateDirectory(tempDir);
        return Path.Combine(tempDir, $"{prefix}_{DateTime.UtcNow.Ticks}.db");
    }

    private static async Task SaveUploadedFile(IFormFile file, string path)
    {
        await using var stream = System.IO.File.Create(path);
        await file.CopyToAsync(stream);
        // stream disposed here — file handle released before caller uses the path
    }

    private void TryDeleteFile(string? path)
    {
        if (string.IsNullOrEmpty(path)) return;
        try
        {
            if (System.IO.File.Exists(path))
                System.IO.File.Delete(path);
        }
        catch (Exception ex)
        {
            // Log but never throw from cleanup — don't mask the original response
            _logger.LogWarning(ex, "Could not delete temp file: {Path}", path);
        }
    }
}