namespace Chores.App.Controls;

/// <summary>A chore's example photos under a title, or nothing when it has none.</summary>
public sealed class ExamplePhotos : VerticalStackLayout
{
    private const double PhotoHeight = 340;

    public ExamplePhotos() => Spacing = 10;

    public void Show(string title, IReadOnlyList<string> photoIds, Func<string, Task<byte[]?>> find)
    {
        IsVisible = photoIds.Count > 0;
        Add(new Label { Text = title, Style = (Style)Application.Current!.Resources["SectionTitle"] });
        foreach (var id in photoIds)
        {
            var frame = new PhotoFrame { HeightRequest = PhotoHeight, Description = "Example photo" };
            Add(frame);
            frame.Load(() => find(id));
        }
    }
}
