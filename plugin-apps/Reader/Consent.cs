using Android.Content;

namespace ZBoard.Reader;

/// <summary>Zustimmung zum Mitlesen (Google Play verlangt sie zusätzlich zum Schalter in den Bedienungshilfen).</summary>
static class Consent
{
    static ISharedPreferences Preferences(Context context) => context.GetSharedPreferences("reader", FileCreationMode.Private)!;

    public static bool Given(Context context) => Preferences(context).GetBoolean("consent", false);

    public static void Set(Context context, bool given) => Preferences(context).Edit()!.PutBoolean("consent", given)!.Apply();
}
