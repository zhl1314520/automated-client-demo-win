using System.Diagnostics;
using FlaUI.Core;
using FlaUI.UIAutomation5;
using Xunit;

namespace WpfClient.Automation.Tests;

/// <summary>
/// Integration tests connecting to a running WPF application via UI Automation.
/// These require a real Windows machine + a live WPF process.
/// Category="Integration" ensures they are skipped during Linux CI builds.
/// </summary>
public class IntegrationTests : IDisposable
{
    private readonly Process? _process;
    private Application? _application;

    public IntegrationTests()
    {
        // Local test flow:
        //   1. Build & publish: docker build --target packager .
        //   2. Copy the .exe to your Windows machine (or build locally first)
        //   3. Run this test after launching the app manually
    }

    [Fact]
    [Trait("Category", "Integration")]
    public void MainWindowName_ShouldBeRecognizable()
    {
        // Skeleton — uncomment when you have a running EXE:
        // var exePath = "./publish/WpfClient.exe";
        // _process = Process.Start(new ProcessStartInfo { FileName = exePath, UseShellExecute = true });
        // Thread.Sleep(1000);
        // _application = Application.AttachOrFindFirst_by_Name("AutomationTarget");
        // Assert.NotNull(_application);
    }

    public void Dispose()
    {
        _process?.Kill();
        _process?.Dispose();
    }
}
