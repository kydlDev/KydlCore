// UiText.cs - Player-facing text of the mod, English only (user rule: no other languages)

using System.Collections.Generic;

namespace KydlCore.Ui;

/// <summary>
///     Player-facing text of the mod, English only (user rule: no other languages). Shared by the game (registered in
///     Plugin.Awake through KydlCore.Common.Loc) and the Unity preview (English). Every key starts with "kydlcore_" so
///     it never clashes with another mod.
/// </summary>
internal static class UiText
{
    internal static readonly Dictionary<string, string> En = new()
    {
        { "kydlcore_menu_title", "KydlCore" },
        { "kydlcore_menu_footer", "Esc to close" },
        { "kydlcore_menu_section", "Example" },
        { "kydlcore_menu_note", "This is the starting menu of the mod. Replace its content in MainMenuView." },
        { "kydlcore_menu_example_switch", "Example switch" },
        { "kydlcore_menu_example_slider", "Example value" },
        { "kydlcore_menu_close", "Close" },
        { "kydlcore_hub_title", "KydlCore Control Panel" },
        { "kydlcore_hub_page_of", "Page: {0} / {1}" },
        { "kydlcore_hub_empty", "No KydlDev mod is loaded." },
        { "kydlcore_hub_page_empty", "This tab has nothing to show yet." },
        { "kydlcore_hub_no_settings", "This mod has no settings." },
        { "kydlcore_keyclash_title", "Key conflicts" },
        { "kydlcore_keyclash_footer", "Esc to close" },
        {
            "kydlcore_keyclash_intro",
            "These keys are used by more than one setting, so one press does several things. Press the key of a " +
            "KydlDev setting to pick a new one. Keys of other mods are changed in that mod's settings. Tick a " +
            "setting to stop being reminded about it."
        },
        { "kydlcore_keyclash_used", "{0} is used by:" },
        { "kydlcore_keyclash_other", "another mod (change it in that mod's settings)" },
        { "kydlcore_keyclash_none", "No key conflicts left." },
        { "kydlcore_keyclash_closes", "This window closes in {0} s." },
        { "kydlcore_keyclash_solved", "{0} is now {1}. Nothing else uses this key." },
        { "kydlcore_keyclash_taken", "{0} is now {1}, but this key is used too." },
        { "kydlcore_keynote_same", "Key conflict with: {0}" },
        { "kydlcore_keynote_may", "May also react to this key: {0}" },
        { "kydlcore_keynote_unused", "Nothing else uses this key." },
        { "kydlcore_keyclash_dismiss", "Do not remind me about these" },
        { "kydlcore_keyclash_close", "Close" },
        { "kydlcore_key_press", "Press a key...  (Esc cancels)" },
        { "kydlcore_close_x", "X" },
        { "kydlcore_zoom_in", "+" },
        { "kydlcore_zoom_out", "-" }
    };


    /// English text (the Unity preview; the game reads the same table through KydlCore.Common.Loc).
    internal static string English(string key)
    {
        string s;
        return En.TryGetValue(key, out s) ? s : key;
    }
}
