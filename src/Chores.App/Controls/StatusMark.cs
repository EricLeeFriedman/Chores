using Chores.Core.Model;
using Microsoft.Maui.Controls.Shapes;

namespace Chores.App.Controls;

/// <summary>A circle that shows how far a chore is. It has a symbol too, so it never depends on color alone.</summary>
public sealed class StatusMark : Border
{
    public static readonly BindableProperty StatusProperty = BindableProperty.Create(
        nameof(Status),
        typeof(ItemStatus),
        typeof(StatusMark),
        ItemStatus.ToDo,
        propertyChanged: (mark, _, _) => ((StatusMark)mark).Draw());

    private readonly Label _symbol = new()
    {
        FontFamily = "BodyBold",
        FontSize = 15,
        HorizontalOptions = LayoutOptions.Center,
        VerticalOptions = LayoutOptions.Center,
    };

    public StatusMark()
    {
        WidthRequest = HeightRequest = 28;
        VerticalOptions = LayoutOptions.Center;
        StrokeShape = new Ellipse();
        StrokeThickness = 2;
        Content = _symbol;
        Draw();
    }

    public ItemStatus Status
    {
        get => (ItemStatus)GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }

    private void Draw()
    {
        var (symbol, fill, text) = Status switch
        {
            ItemStatus.Waiting => ("…", "Yellow", "Ink"),
            ItemStatus.SentBack => ("!", "Red", "White"),
            ItemStatus.Approved => ("✓", "Green", "White"),
            _ => ("", "White", "Ink"),
        };

        _symbol.Text = symbol;
        _symbol.TextColor = Find(text);
        BackgroundColor = Find(fill);
        Stroke = Find(Status == ItemStatus.ToDo ? "Outline" : fill);

        static Color Find(string name) => name == "White" ? Colors.White : (Color)Application.Current!.Resources[name];
    }
}
