using System.Text;

namespace StockDesk.Tests.Helpers;

public static class SampleFiles
{
    public static byte[] Bytes(string name) =>
        File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Samples", name));

    public static Stream Open(string name) => new MemoryStream(Bytes(name));

    public static Stream FromText(string text) => new MemoryStream(Encoding.UTF8.GetBytes(text));
}
