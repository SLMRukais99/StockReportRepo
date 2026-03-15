namespace PosStockApi.Helpers;

/// <summary>
/// Ensures temp .db files downloaded from Google Drive / Dropbox are always deleted after the request,
/// even if an exception is thrown.
/// </summary>
public sealed class TempFileGuard : IDisposable
{
    private readonly string _path;
    private bool _disposed;

    public string Path => _path;

    public TempFileGuard(string path) => _path = path;

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try
        {
            if (File.Exists(_path))
                File.Delete(_path);
        }
        catch
        {
            // Best-effort cleanup — log but don't throw
        }
    }
}