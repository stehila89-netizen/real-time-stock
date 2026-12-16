namespace StockDesk.Api.Providers;

/// <summary>TASE quotes prices in agorot (1/100 ILS). This is the single place that converts them.</summary>
public static class AgorotConverter
{
    public static decimal ToIls(decimal agorot) => agorot / 100m;
}
