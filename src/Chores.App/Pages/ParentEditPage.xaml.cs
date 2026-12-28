using Chores.Core.Model;
using Chores.Core.ViewModels;

namespace Chores.App.Pages;

/// <summary>Adds a chore, or changes one.</summary>
public partial class ParentEditPage : ContentPage
{
    private readonly EditChoreViewModel _edit;
    private readonly ParentChoresViewModel _chores;

    public ParentEditPage(EditChoreViewModel edit, ParentChoresViewModel chores)
    {
        InitializeComponent();
        BindingContext = _edit = edit;
        _chores = chores;
        Existing.IsVisible = !edit.IsNew;
        Copy.IsEnabled = chores.OtherKids.Any();
    }

    private void OnModePicked(Choice mode) => _edit.PickMode(mode);

    private void OnDayPicked(Choice day) => _edit.PickDay(day);

    private async void OnSave(object? sender, EventArgs e) => await FinishAsync(_edit.SaveAsync);

    private async void OnPause(object? sender, EventArgs e) =>
        await FinishAsync(() => _chores.SetPausedAsync(Chore, !Chore.Paused));

    private async void OnRemove(object? sender, EventArgs e)
    {
        if (await DisplayAlertAsync($"Remove {Chore.Name}?", "Past days are kept.", "Remove", "Cancel"))
        {
            await FinishAsync(() => _chores.RemoveAsync(Chore));
        }
    }

    private async void OnCopy(object? sender, EventArgs e)
    {
        var kids = _chores.OtherKids.ToList();
        var name = await DisplayActionSheetAsync("Copy to", "Cancel", null, [.. kids.Select(k => k.Name)]);
        if (kids.Find(k => k.Name == name) is { } kid)
        {
            await FinishAsync(() => _chores.CopyAsync(Chore, kid));
        }
    }

    private Chore Chore => _edit.Chore!;

    // Covers the buttons too, so a second tap can't do it twice.
    private async Task FinishAsync(Func<Task> change)
    {
        IsEnabled = false;
        await change();
        await Navigation.PopAsync();
    }
}
