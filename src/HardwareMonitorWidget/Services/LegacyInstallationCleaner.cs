using Microsoft.Extensions.Logging;

namespace HardwareMonitorWidget.Services;

public static class LegacyInstallationCleaner
{
    private static readonly string[] ObsoleteFiles =
    [
        "D3DCompiler_47_cor3.dll",
        "libMonoPosixHelper.dll",
        "MonoPosixHelper.dll",
        "PenImc_cor3.dll",
        "PresentationNative_cor3.dll",
        "vcruntime140_cor3.dll",
        "wpfgfx_cor3.dll",
        "Microsoft.Bcl.AsyncInterfaces.dll",
        "Microsoft.Bcl.AsyncInterfaces.xml",
        "Newtonsoft.Json.dll",
        "Newtonsoft.Json.xml",
        "OpenHardwareMonitorLib.dll",
        "OpenHardwareMonitorLib.sys",
        "System.Buffers.dll",
        "System.Buffers.xml",
        "System.IO.Pipelines.dll",
        "System.IO.Pipelines.xml",
        "System.Memory.dll",
        "System.Memory.xml",
        "System.Numerics.Vectors.dll",
        "System.Numerics.Vectors.xml",
        "System.Runtime.CompilerServices.Unsafe.dll",
        "System.Runtime.CompilerServices.Unsafe.xml",
        "System.Text.Encodings.Web.dll",
        "System.Text.Encodings.Web.xml",
        "System.Text.Json.dll",
        "System.Text.Json.xml",
        "System.Threading.Tasks.Extensions.dll",
        "System.Threading.Tasks.Extensions.xml",
    ];

    public static void Cleanup(string applicationDirectory, ILogger logger)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationDirectory);
        ArgumentNullException.ThrowIfNull(logger);

        foreach (string fileName in ObsoleteFiles)
        {
            string path = Path.Combine(applicationDirectory, fileName);
            try
            {
                if (!File.Exists(path))
                {
                    continue;
                }

                File.Delete(path);
                logger.LogInformation("Removed obsolete application file {FilePath}.", path);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(exception, "Could not remove obsolete application file {FilePath}.", path);
            }
        }
    }
}
