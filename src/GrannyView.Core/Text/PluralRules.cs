namespace GrannyView.Core.Text;

public enum PluralForm { One, Other }

/// <summary>Picks the singular/plural resource key ("סנכרן תמונה אחת" vs "סנכרן 42 תמונות").</summary>
public static class PluralRules
{
    public static PluralForm For(int count) => count == 1 ? PluralForm.One : PluralForm.Other;

    public static string SyncButtonKey(int count) => "SyncButton_" + For(count);
}
