using Microsoft.Maui.Controls.Shapes;

namespace Chores.App.Controls;

/// <summary>A photo that can take a moment to arrive, or may not arrive at all.</summary>
public sealed class PhotoFrame : Border
{
    private readonly Image _photo = new() { IsVisible = false };
    private readonly Label _status = new()
    {
        Text = "Loading…",
        FontSize = 14,
        HorizontalOptions = LayoutOptions.Center,
        VerticalOptions = LayoutOptions.Center,
        HorizontalTextAlignment = TextAlignment.Center,
    };

    public PhotoFrame()
    {
        StrokeThickness = 0;
        StrokeShape = new RoundRectangle { CornerRadius = 16 };
        Content = new Grid { _status, _photo };
    }

    public Aspect Aspect
    {
        get => _photo.Aspect;
        set => _photo.Aspect = value;
    }

    /// <summary>What a screen reader says once the photo is there.</summary>
    public string Description
    {
        get => SemanticProperties.GetDescription(_photo);
        set => SemanticProperties.SetDescription(_photo, value);
    }

    public async void Load(Func<Task<byte[]?>> find)
    {
        try
        {
            if (await find() is { } jpeg)
            {
                _photo.Source = ImageSource.FromStream(() => new MemoryStream(jpeg));
                _photo.IsVisible = true;
                _status.IsVisible = false;
            }
            else
            {
                _status.Text = "Photo deleted";
            }
        }
        catch (Exception)
        {
            // Almost always a lost connection. The rest of the screen still works.
            _status.Text = "It didn't load. Go back and try again.";
        }
    }
}
