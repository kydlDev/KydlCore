// WebhookField.cs - the text box of a webhook address: hidden behind a blurred strip until the player opens the eye

using KydlCore.Common;
using KydlCore.Ui;
using UnityEngine.UIElements;

namespace KydlCore.Presentation.Hub.Pages;

/// <summary>
///     Puts a cover over a text box and an eye at its right (user 2026-12-23). The rules are in
///     <see cref="WebhookCover" />. While the address is hidden the box itself is not drawn and takes no input.
/// </summary>
internal sealed class WebhookField : VisualElement
{
    private const int EyeSize = 22;
    private const int EyeGap = 6;
    private const int CoverRadius = 4;
    private const int StripMargin = 6;
    private const float WholeBox = 100f;

    private readonly VisualElement _cover = new() { name = "kydl-webhook-cover" };
    private readonly EyeIcon _eye = new() { name = "kydl-webhook-eye" };
    private readonly TextField _field;
    private readonly WebhookCover _state = new();

    internal WebhookField(TextField field)
    {
        _field = field;
        name = "kydl-text";
        style.flexDirection = FlexDirection.Row;
        style.alignItems = Align.Center;
        Add(CoveredBox());
        Add(_eye);
        _eye.style.width = EyeSize;
        _eye.style.height = EyeSize;
        _eye.style.marginLeft = EyeGap;
        _eye.style.flexShrink = 0;
        _eye.RegisterCallback<ClickEvent>(_ => Toggle());
        UiPad.Mark(_eye, () => Toggle(), null, () => $"Eye of a webhook box ({_state.Describe()})");
        field.RegisterValueChangedCallback(_ => Refresh());
        field.RegisterCallback<FocusInEvent>(_ => SetTyping(true));
        field.RegisterCallback<FocusOutEvent>(_ => SetTyping(false));
        Refresh();
        ModLog.Verbose($"WebhookField.WebhookField: {_state.Describe()}");
    }

    /// <summary>empty, hidden or shown (read by the TestLab hooks).</summary>
    internal string State => _state.Describe();

    /// <summary>Shows another value (the mod or the server changed the setting).</summary>
    internal void Show(string value)
    {
        _field.SetValueWithoutNotify(value ?? "");
        Refresh();
        ModLog.Verbose($"WebhookField.Show: {_state.Describe()}");
    }

    /// <summary>What a click on the eye does.</summary>
    internal string Toggle()
    {
        _state.Toggle();
        Refresh();
        ModLog.Verbose($"WebhookField.Toggle: returns {State}");
        return State;
    }

    /// <summary>What the player types (the TestLab hooks type without a keyboard).</summary>
    internal string Type(string text)
    {
        _field.value = text;
        ModLog.Verbose($"WebhookField.Type: returns {State}");
        return State;
    }

    private VisualElement CoveredBox()
    {
        var holder = new VisualElement();
        foreach (VisualElement part in new[] { holder, _field })
        {
            part.style.flexGrow = 1;
            part.style.flexShrink = 1;
            part.style.minWidth = 0;
        }

        _cover.style.backgroundColor = UiKit.Track;
        UiKit.Borders(_cover, 1, UiKit.Border);
        UiKit.Radius(_cover, CoverRadius);
        Fill(_cover, 0);
        var strip = new VisualElement { pickingMode = PickingMode.Ignore };
        strip.style.backgroundImage = new StyleBackground(BlurStrip.Texture());
        strip.style.backgroundSize = new BackgroundSize(Length.Percent(WholeBox), Length.Percent(WholeBox));
        strip.style.unityBackgroundImageTintColor = UiKit.ValueColor;
        Fill(strip, StripMargin);
        _cover.Add(strip);
        holder.Add(_field);
        holder.Add(_cover);
        ModLog.Verbose($"WebhookField.CoveredBox: {holder.childCount} parts");
        return holder;
    }

    private static void Fill(VisualElement part, int side)
    {
        part.style.position = Position.Absolute;
        part.style.left = side;
        part.style.right = side;
        part.style.top = 0;
        part.style.bottom = 0;
        ModLog.Verbose($"WebhookField.Fill: {part.name}, {side} px at the sides");
    }

    private void SetTyping(bool typing)
    {
        _state.Typing = typing;
        Refresh();
        ModLog.Verbose($"WebhookField.SetTyping: {typing}, {_state.Describe()}");
    }

    private void Refresh()
    {
        string text = _field.value ?? "";
        _state.HasText = text.Length > 0;
        bool hidden = _state.Hidden;
        _cover.style.display = hidden ? DisplayStyle.Flex : DisplayStyle.None;
        _field.style.visibility = hidden ? Visibility.Hidden : Visibility.Visible;
        ConfigPage.WrapText(_field, hidden ? WhiteSpace.NoWrap : WhiteSpace.Normal);
        _eye.style.display = _state.EyeShown ? DisplayStyle.Flex : DisplayStyle.None;
        _eye.Crossed = hidden;
        style.width = ConfigControlMap.TextWidth(hidden ? "" : text) + (_state.EyeShown ? EyeSize + EyeGap : 0);
        ModLog.Verbose($"WebhookField.Refresh: {_state.Describe()}, eye {_state.EyeShown}");
    }
}
