using Monze.Application;

namespace Monze.Ui;

public static class MonzeEmbedColors
{
    public const string Info = "#2563EB";
    public const string Success = "#16A34A";
    public const string Warning = "#D97706";
    public const string Error = "#DC2626";

    public static string For(MonzeTone tone)
        => tone switch
        {
            MonzeTone.Ok => Success,
            MonzeTone.Warn => Warning,
            MonzeTone.Error => Error,
            _ => Info
        };

    public static bool IsInformational(string color)
        => string.Equals(color, Info, StringComparison.Ordinal);
}
