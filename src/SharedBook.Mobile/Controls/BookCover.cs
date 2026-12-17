using Microsoft.Maui.Controls.Shapes;

namespace SharedBook.Mobile.Controls;

/// <summary>
/// Une couverture dessinée, en attendant les vraies : la couleur de reliure du livre, son titre, et l'ombre du dos.
/// </summary>
public sealed class BookCover : ContentView
{
    public static readonly BindableProperty TitleProperty = BindableProperty.Create(
        nameof(Title), typeof(string), typeof(BookCover), string.Empty, propertyChanged: Update);

    public static readonly BindableProperty CoverColorProperty = BindableProperty.Create(
        nameof(CoverColor), typeof(string), typeof(BookCover), "#2D4A7A", propertyChanged: Update);

    private readonly Label _title = new()
    {
        FontFamily = "OpenSansSemibold",
        FontSize = 11,
        TextColor = Colors.White,
        LineBreakMode = LineBreakMode.WordWrap,
        MaxLines = 4,
    };

    private readonly Border _cover;

    public BookCover()
    {
        _cover = new Border
        {
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(3, 8, 3, 8) },
            Padding = new Thickness(10, 10, 6, 8),
            Content = _title,
        };

        // La couverture est décorative : le titre est déjà lu à côté par les lecteurs d'écran.
        AutomationProperties.SetIsInAccessibleTree(this, false);
        Content = new Grid
        {
            Children =
            {
                _cover,
                new BoxView { WidthRequest = 4, HorizontalOptions = LayoutOptions.Start, Color = Color.FromRgba(0, 0, 0, 0.22) },
            },
        };
        Update(this, string.Empty, string.Empty);
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string CoverColor
    {
        get => (string)GetValue(CoverColorProperty);
        set => SetValue(CoverColorProperty, value);
    }

    private static void Update(BindableObject bindable, object oldValue, object newValue)
    {
        var cover = (BookCover)bindable;
        cover._title.Text = cover.Title;
        cover._cover.BackgroundColor = Color.FromArgb(cover.CoverColor);
    }
}
