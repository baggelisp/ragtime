using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Extensions.Options;

namespace Ragtime.Api.Documents;

/// <summary>Extracts text in a child process of this app, with a memory limit and a time limit.</summary>
internal sealed partial class IsolatedTextExtractor(
    IOptions<DocumentsOptions> options,
    ILogger<IsolatedTextExtractor> logger)
{
    private const int MaxBytesPerCharacter = 4;
    private const string WindowsRootVariable = "SystemRoot";

    public async Task<string> ExtractAsync(DocumentFile file, CancellationToken cancellationToken)
    {
        using var process = Process.Start(CreateStartInfo(file.Type))
            ?? throw new InvalidOperationException("The extraction process did not start.");

        // A real clock on purpose: the limit is about how long the machine is busy.
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(options.Value.ExtractionTimeout);

        try
        {
            var sending = SendAsync(process, file.Bytes, deadline.Token);
            var receiving = ReceiveAsync(process.StandardOutput.BaseStream, deadline.Token);
            var draining = process.StandardError.BaseStream.CopyToAsync(Stream.Null, deadline.Token);
            await Task.WhenAll(sending, receiving, draining, process.WaitForExitAsync(deadline.Token));

            return DecideText(process.ExitCode, await receiving);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            LogTimedOut(options.Value.ExtractionTimeout);
            throw new ExtractionException(DocumentFailureCodes.FileUnreadable);
        }
        finally
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
        }
    }

    /// <summary>The child gets the runtime settings only, never the app's configuration or secrets.</summary>
    internal ProcessStartInfo CreateStartInfo(DocumentFileType type)
    {
        var limits = new ExtractionLimits(options.Value.MaxExtractedCharacters, options.Value.MaxUncompressedBytes);
        var startInfo = new ProcessStartInfo(FindDotnetHost())
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = AppContext.BaseDirectory,
        };
        startInfo.ArgumentList.Add(typeof(IsolatedTextExtractor).Assembly.Location);
        foreach (var argument in ExtractionProcess.CreateArguments(type, limits)) startInfo.ArgumentList.Add(argument);

        var windowsRoot = Environment.GetEnvironmentVariable(WindowsRootVariable);
        startInfo.Environment.Clear();
        if (windowsRoot is not null) startInfo.Environment[WindowsRootVariable] = windowsRoot;
        // The runtime reads this limit as a hexadecimal number.
        startInfo.Environment["DOTNET_GCHeapHardLimit"] =
            options.Value.ExtractionMemoryLimitBytes.ToString("X", CultureInfo.InvariantCulture);
        startInfo.Environment["DOTNET_gcServer"] = "0";
        startInfo.Environment["DOTNET_EnableDiagnostics"] = "0";

        return startInfo;
    }

    /// <summary>
    /// The <c>dotnet</c> that runs this app. The current process is not always it: <c>dotnet run</c> and the tests
    /// start an executable of their own.
    /// </summary>
    private static string FindDotnetHost()
    {
        // The runtime lives in <root>/shared/Microsoft.NETCore.App/<version>/.
        var root = Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "..", "..", "..");

        return Path.GetFullPath(Path.Combine(root, OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet"));
    }

    private static async Task SendAsync(Process process, byte[] bytes, CancellationToken cancellationToken)
    {
        try
        {
            await process.StandardInput.BaseStream.WriteAsync(bytes, cancellationToken);
            process.StandardInput.Close();
        }
        catch (IOException)
        {
            // The child ended before reading everything; its exit code says why.
        }
    }

    private async Task<byte[]> ReceiveAsync(Stream output, CancellationToken cancellationToken)
    {
        var maxBytes = (long)options.Value.MaxExtractedCharacters * MaxBytesPerCharacter;
        using var received = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = await output.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (received.Length + read > maxBytes)
            {
                throw new ExtractionException(DocumentFailureCodes.DocumentTooLong);
            }

            received.Write(buffer, 0, read);
        }

        return received.ToArray();
    }

    private string DecideText(int exitCode, byte[] output)
    {
        if (exitCode == 0) return Encoding.UTF8.GetString(output);

        if (exitCode == ExtractionProcess.FailureExitCode)
        {
            throw new ExtractionException(Encoding.UTF8.GetString(output));
        }

        LogCrashed(exitCode);
        throw new ExtractionException(DocumentFailureCodes.FileUnreadable);
    }

    [LoggerMessage(LogLevel.Warning, "Text extraction did not finish within {Timeout}.")]
    private partial void LogTimedOut(TimeSpan timeout);

    [LoggerMessage(LogLevel.Warning, "The text extraction process ended with exit code {ExitCode}.")]
    private partial void LogCrashed(int exitCode);
}
