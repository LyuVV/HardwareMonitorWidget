using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace HardwareMonitorWidget.Updating;

[ExcludeFromCodeCoverage]
public sealed class ProcessUpdateHelperStarter : IUpdateHelperProcessStarter
{
    public IUpdateHelperProcess Start(ProcessStartInfo startInfo)
    {
        Process process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("The update helper process could not be started.");
        return new ProcessUpdateHelper(process);
    }

    private sealed class ProcessUpdateHelper(Process process) : IUpdateHelperProcess
    {
        public int Id => process.Id;

        public void Dispose() => process.Dispose();
    }
}
