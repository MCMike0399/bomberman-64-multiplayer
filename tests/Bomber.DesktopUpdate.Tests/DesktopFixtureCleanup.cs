using System.Diagnostics;

internal static class DesktopFixtureCleanup
{
    // After the owned processes exit, Windows can still be releasing their executable images.
    internal static async Task RemoveAsync(string root)
    {
        var elapsed = Stopwatch.StartNew();
        while (true)
        {
            try
            {
                Directory.Delete(root, recursive: true);
                return;
            }
            catch (DirectoryNotFoundException) when (!Directory.Exists(root))
            {
                return;
            }
            catch (Exception error) when (OperatingSystem.IsWindows() &&
                error is IOException or UnauthorizedAccessException &&
                (error.HResult & 0xffff) is 5 or 32 or 33 && elapsed.Elapsed < TimeSpan.FromSeconds(5))
            {
                await Task.Delay(100);
            }
        }
    }
}
