using Chores.App.Controls;
using Chores.Core.Model;
using Chores.Core.ViewModels;

namespace Chores.App.Pages;

/// <summary>Adds a chore, or changes one.</summary>
public partial class ParentEditPage : ContentPage
{
    private const string TakePhoto = "Take a photo";
    private const string PickPhoto = "Choose from gallery";

    private readonly EditChoreViewModel _edit;
    private readonly ParentChoresViewModel _chores;

    public ParentEditPage(EditChoreViewModel edit, ParentChoresViewModel chores)
    {
        InitializeComponent();
        BindingContext = _edit = edit;
        _chores = chores;
        Existing.IsVisible = !edit.IsNew;
        Copy.IsEnabled = chores.OtherKids.Any();
        foreach (var photo in edit.Examples)
        {
            Show(photo);
        }
    }

    private void OnModePicked(Choice mode) => _edit.PickMode(mode);

    private void OnDayPicked(Choice day) => _edit.PickDay(day);

    private async void OnAddExample(object? sender, EventArgs e)
    {
        switch (await DisplayActionSheetAsync("Add an example", "Cancel", null, TakePhoto, PickPhoto))
        {
            case TakePhoto:
                await CameraPage.OpenAsync(this, "What done looks like", "Use photo", jpeg =>
                {
                    Show(_edit.AddExample(jpeg));
                    return Task.CompletedTask;
                });
                break;
            case PickPhoto:
                await PickAsync();
                break;
        }
    }

    private async Task PickAsync()
    {
        // Stay on this page until the photos are ready, so Save can't leave them out.
        IsEnabled = false;
        try
        {
            var left = _edit.ExamplesLeft;
            var picked = await MediaPicker.Default.PickPhotosAsync(new() { SelectionLimit = left });

            // Some phones let people pick more than the limit.
            foreach (var file in picked.Take(left))
            {
                var jpeg = await Task.Run(async () =>
                {
                    await using var picture = await file.OpenReadAsync();
                    return Jpeg.Shrink(picture);
                });
                Show(_edit.AddExample(jpeg));
            }
        }
        catch (Exception)
        {
            // The gallery can hold damaged pictures, or ones that are only online.
            await DisplayAlertAsync("That didn't work", "The photo couldn't be opened. Try another one.", "OK");
        }
        finally
        {
            IsEnabled = true;
        }
    }

    private void Show(ExamplePhoto photo)
    {
        var frame = new PhotoFrame { WidthRequest = 72, HeightRequest = 72, Aspect = Aspect.AspectFill, Description = "Example photo, tap to remove" };
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) =>
        {
            if (await DisplayAlertAsync("Remove this example?", null, "Remove", "Cancel"))
            {
                _edit.RemoveExample(photo);
                Examples.Remove(frame);
            }
        };
        frame.GestureRecognizers.Add(tap);

        Examples.Insert(Examples.IndexOf(AddExample), frame);
        frame.Load(() => _edit.FindAsync(photo));
    }

    private async void OnSave(object? sender, EventArgs e)
    {
        try
        {
            await FinishAsync(_edit.SaveAsync);
        }
        catch (Exception)
        {
            await DisplayAlertAsync("It didn't save", "New photos need a connection. Check yours and try again.", "OK");
            IsEnabled = true;
        }
    }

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
