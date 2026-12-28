using Chores.Core.ViewModels;

namespace Chores.App.Pages;

public partial class ParentChoresPage : LivePage
{
    private readonly ParentChoresViewModel _chores;

    public ParentChoresPage(ParentChoresViewModel chores)
    {
        InitializeComponent();
        BindingContext = _chores = chores;
    }

    protected override void Start() => _chores.Show();

    protected override void Stop() => _chores.Hide();

    private void OnKidPicked(Choice kid) => _chores.Pick(kid);

    private async void OnAdd(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new ParentEditPage(_chores.Edit(), _chores));

    private async void OnChoreTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Border { BindingContext: SetUpRow row })
        {
            await Navigation.PushAsync(new ParentEditPage(_chores.Edit(row.Chore), _chores));
        }
    }
}
