using Chores.Core.Model;
using Chores.Core.ViewModels;

namespace Chores.App.Pages;

public partial class KidTodayPage : ContentPage
{
    private readonly Person _kid;
    private readonly KidTodayViewModel _today;

    public KidTodayPage(Person kid, KidTodayViewModel today)
    {
        InitializeComponent();
        _kid = kid;
        BindingContext = _today = today;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _today.ShowAsync(_kid);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _today.Hide();
    }

    private async void OnChoreTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Border { BindingContext: ChoreRow { Status: ItemStatus.ToDo or ItemStatus.SentBack } row })
        {
            await Navigation.PushAsync(new KidChorePage(row, _today));
        }
    }
}
