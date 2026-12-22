using System.Globalization;
using System.Text;

namespace Ragtime.Api.Documents;

/// <summary>
/// What the app does when started as <c>extract &lt;type&gt; &lt;max characters&gt; &lt;max unpacked bytes&gt;</c>:
/// it reads one file from standard input and writes its text to standard output. Parsing runs in this throwaway
/// process, because a small hostile file can use gigabytes of memory or never finish.
/// </summary>
internal static class ExtractionProcess
{
    public const string Command = "extract";

    /// <summary>The output is a failure code instead of text.</summary>
    public const int FailureExitCode = 2;

    public static bool IsRequested(string[] args) => args is [Command, ..];

    public static IReadOnlyList<string> CreateArguments(DocumentFileType type, ExtractionLimits limits) =>
    [
        Command,
        type.ToString(),
        limits.MaxCharacters.ToString(CultureInfo.InvariantCulture),
        limits.MaxUncompressedBytes.ToString(CultureInfo.InvariantCulture),
    ];

    public static int Run(string[] args)
    {
        var type = Enum.Parse<DocumentFileType>(args[1]);
        var limits = new ExtractionLimits(
            int.Parse(args[2], CultureInfo.InvariantCulture),
            long.Parse(args[3], CultureInfo.InvariantCulture));
        using var output = Console.OpenStandardOutput();

        try
        {
            var text = DocumentFileTypes.ExtractText(new DocumentFile(type, ReadInput()), limits);
            output.Write(Encoding.UTF8.GetBytes(text));

            return 0;
        }
        catch (ExtractionException exception)
        {
            output.Write(Encoding.UTF8.GetBytes(exception.FailureCode));

            return FailureExitCode;
        }
        catch (OutOfMemoryException)
        {
            // The heap limit was reached: the file holds far more than it may.
            output.Write(Encoding.UTF8.GetBytes(DocumentFailureCodes.DocumentTooLong));

            return FailureExitCode;
        }
    }

    private static byte[] ReadInput()
    {
        using var input = Console.OpenStandardInput();
        using var bytes = new MemoryStream();
        input.CopyTo(bytes);

        return bytes.ToArray();
    }
}
