using System.IO.Compression;
using System.Text;

namespace Ragtime.UnitTests.Documents;

/// <summary>A PDF of a few dozen kilobytes whose one page holds millions of letters once unpacked.</summary>
internal static class PdfBomb
{
    private const int Lines = 300_000;
    private const int LettersPerLine = 60;

    public static byte[] Create()
    {
        var content = Compress($"({new string('a', LettersPerLine)}) Tj\n");
        using var pdf = new MemoryStream();
        var offsets = new List<long>();

        Write(pdf, "%PDF-1.7\n");
        AddObject("<< /Type /Catalog /Pages 2 0 R >>");
        AddObject("<< /Type /Pages /Kids [3 0 R] /Count 1 >>");
        AddObject("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Contents 4 0 R "
            + "/Resources << /Font << /F1 5 0 R >> >> >>");
        offsets.Add(pdf.Position);
        Write(pdf, $"4 0 obj\n<< /Filter /FlateDecode /Length {content.Length} >>\nstream\n");
        pdf.Write(content);
        Write(pdf, "\nendstream\nendobj\n");
        AddObject("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>");

        var tableOffset = pdf.Position;
        Write(pdf, $"xref\n0 {offsets.Count + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets) Write(pdf, $"{offset:D10} 00000 n \n");
        Write(pdf, $"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R >>\nstartxref\n{tableOffset}\n%%EOF\n");

        return pdf.ToArray();

        void AddObject(string body)
        {
            offsets.Add(pdf.Position);
            Write(pdf, $"{offsets.Count} 0 obj\n{body}\nendobj\n");
        }
    }

    private static byte[] Compress(string line)
    {
        var lineBytes = Encoding.ASCII.GetBytes(line);
        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            zlib.Write("BT /F1 12 Tf 10 700 Td\n"u8);
            for (var index = 0; index < Lines; index++) zlib.Write(lineBytes);
            zlib.Write("ET\n"u8);
        }

        return compressed.ToArray();
    }

    private static void Write(Stream stream, string text) => stream.Write(Encoding.ASCII.GetBytes(text));
}
