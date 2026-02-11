namespace Orr_rownolegle;

public class MenuOption
{
    public string Label { get; }
    public Action? OnSelect { get; }

    public MenuOption(string label, Action? onSelect = null)
    {
        Label = label;
        OnSelect = onSelect;
    }
}

