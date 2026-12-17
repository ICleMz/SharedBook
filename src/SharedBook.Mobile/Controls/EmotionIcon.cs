using EmotionKind = SharedBook.Contracts.Reactions.Emotion;

namespace SharedBook.Mobile.Controls;

/// <summary>
/// Une émotion dessinée (❤️ 😂 😱 😭 😡, à la façon de SharedBook) plutôt qu'un emoji du système :
/// elle est identique sur iPhone et Android, et prend la couleur qu'on veut.
/// Les tracés sont ceux de la maquette, dans une grille de 24 × 24.
/// </summary>
public sealed class EmotionIcon : GraphicsView
{
    public static readonly BindableProperty EmotionProperty = BindableProperty.Create(
        nameof(Emotion), typeof(EmotionKind?), typeof(EmotionIcon), null, propertyChanged: Redraw);

    public static readonly BindableProperty ColorProperty = BindableProperty.Create(
        nameof(Color), typeof(Color), typeof(EmotionIcon), Colors.Black, propertyChanged: Redraw);

    private readonly EmotionDrawable _drawable = new();

    public EmotionIcon()
    {
        Drawable = _drawable;
        BackgroundColor = Colors.Transparent;
        WidthRequest = 28;
        HeightRequest = 28;

        // Une icône ne fait que s'afficher. Sur Android, une GraphicsView capte les touchers :
        // sans cela, un appui sur l'icône n'atteindrait jamais la carte qui la contient.
        InputTransparent = true;
    }

    public EmotionKind? Emotion
    {
        get => (EmotionKind?)GetValue(EmotionProperty);
        set => SetValue(EmotionProperty, value);
    }

    public Color Color
    {
        get => (Color)GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
    }

    private static void Redraw(BindableObject bindable, object oldValue, object newValue)
    {
        var icon = (EmotionIcon)bindable;
        icon._drawable.Value = icon.Emotion;
        icon._drawable.Ink = icon.Color;
        icon.Invalidate();
    }

    private sealed class EmotionDrawable : IDrawable
    {
        private static readonly PathF Heart =
            PathBuilder.Build("M12 20C12 20 4.5 15.4 4.5 9.8A4.2 4.2 0 0 1 12 7.2A4.2 4.2 0 0 1 19.5 9.8C19.5 15.4 12 20 12 20Z");

        public EmotionKind? Value { get; set; }

        public Color Ink { get; set; } = Colors.Black;

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            if (Value is not { } emotion)
            {
                return;
            }

            var scale = Math.Min(dirtyRect.Width, dirtyRect.Height) / 24f;
            canvas.SaveState();
            canvas.Translate(dirtyRect.Center.X - (12 * scale), dirtyRect.Center.Y - (12 * scale));
            canvas.Scale(scale, scale);
            canvas.StrokeColor = Ink;
            canvas.FillColor = Ink;
            canvas.StrokeSize = 1.7f;
            canvas.StrokeLineCap = LineCap.Round;
            canvas.StrokeLineJoin = LineJoin.Round;

            if (emotion == EmotionKind.Love)
            {
                canvas.FillPath(Heart);
            }
            else
            {
                canvas.DrawCircle(12, 12, 9);
                DrawFace(canvas, emotion);
            }

            canvas.RestoreState();
        }

        private static void DrawFace(ICanvas canvas, EmotionKind emotion)
        {
            switch (emotion)
            {
                case EmotionKind.Laugh:
                    canvas.DrawPath(PathBuilder.Build("M8 10.2Q9 8.9 10 10.2M14 10.2Q15 8.9 16 10.2"));
                    canvas.FillPath(PathBuilder.Build("M7.8 13.5H16.2A4.2 4.2 0 0 1 7.8 13.5Z"));
                    break;
                case EmotionKind.Shock:
                    canvas.FillCircle(9, 10, 1);
                    canvas.FillCircle(15, 10, 1);
                    canvas.DrawCircle(12, 15.5f, 2.2f);
                    break;
                case EmotionKind.Sadness:
                    canvas.FillCircle(9, 10, 1);
                    canvas.FillCircle(15, 10, 1);
                    canvas.DrawPath(PathBuilder.Build("M8.5 16.5Q12 13.5 15.5 16.5"));
                    canvas.FillPath(PathBuilder.Build("M15.8 12.2Q17 13.8 15.8 14.6Q14.6 13.8 15.8 12.2Z"));
                    break;
                case EmotionKind.Anger:
                    canvas.DrawPath(PathBuilder.Build("M7.5 8.3L10.5 9.8M16.5 8.3L13.5 9.8"));
                    canvas.FillCircle(9.5f, 11.5f, 1);
                    canvas.FillCircle(14.5f, 11.5f, 1);
                    canvas.DrawLine(9, 16.2f, 15, 16.2f);
                    break;
            }
        }
    }
}
