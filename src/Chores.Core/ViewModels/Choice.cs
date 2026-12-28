using CommunityToolkit.Mvvm.ComponentModel;

namespace Chores.Core.ViewModels;

/// <summary>One of a few options shown side by side.</summary>
public sealed partial class Choice(string text, string? spoken = null) : ObservableObject
{
    public string Text => text;

    /// <summary>For screen readers, since the selected look is only visual.</summary>
    public string Spoken => IsOn ? $"{spoken ?? text}, selected" : spoken ?? text;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Spoken))]
    public partial bool IsOn { get; set; }
}
