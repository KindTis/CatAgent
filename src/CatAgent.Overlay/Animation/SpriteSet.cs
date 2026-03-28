namespace CatAgent.Overlay.Animation;

public static class SpriteSet
{
    public const string Idle = "idle";
    public const string Disconnect = "disconnect";
    public const string In0 = "in_0";
    public const string In1 = "in_1";
    public const string Out0 = "out_0";
    public const string Out1 = "out_1";

    public static readonly IReadOnlyList<string> RequiredAssets = new[]
    {
        Idle,
        Disconnect,
        In0,
        In1,
        Out0,
        Out1
    };

    public static bool IsKnownAsset(string assetKey)
    {
        return RequiredAssets.Contains(assetKey, StringComparer.Ordinal);
    }
}
