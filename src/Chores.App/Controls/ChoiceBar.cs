using Chores.Core.ViewModels;

namespace Chores.App.Controls;

/// <summary>A row of equally wide buttons, one for each choice.</summary>
public sealed class ChoiceBar : Grid
{
    public static readonly BindableProperty ChoicesProperty = BindableProperty.Create(
        nameof(Choices),
        typeof(IReadOnlyList<Choice>),
        typeof(ChoiceBar),
        propertyChanged: (bar, _, _) => ((ChoiceBar)bar).Build());

    public ChoiceBar() => ColumnSpacing = 5;

    public event Action<Choice>? Picked;

    public IReadOnlyList<Choice>? Choices
    {
        get => (IReadOnlyList<Choice>?)GetValue(ChoicesProperty);
        set => SetValue(ChoicesProperty, value);
    }

    private void Build()
    {
        Children.Clear();
        ColumnDefinitions.Clear();

        foreach (var choice in Choices ?? [])
        {
            var button = new Button
            {
                Text = choice.Text,
                BindingContext = choice,
                Style = (Style)Application.Current!.Resources["ChoiceButton"],
            };
            button.SetBinding(SemanticProperties.DescriptionProperty, static (Choice c) => c.Spoken);
            button.Clicked += (_, _) => Picked?.Invoke(choice);

            ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            this.Add(button, ColumnDefinitions.Count - 1);
        }
    }
}
