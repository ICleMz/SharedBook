using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace SharedBook.Mobile.Core.Voices;

/// <summary>
/// Un vocal qu'on peut écouter, tel que l'affiche un écran : celui d'un ami, téléchargé à la première écoute,
/// ou le sien, qu'on vient d'enregistrer. Se crée avec <see cref="VoicePlayer"/>, qui le joue.
/// </summary>
public sealed partial class VoiceNote : ObservableObject
{
    private readonly VoicePlayer _player;

    internal VoiceNote(VoicePlayer player, TimeSpan duration, Guid? reactionId, string? localPath, bool isUnheard)
    {
        _player = player;
        Duration = duration;
        ReactionId = reactionId;
        LocalPath = localPath;
        IsUnheard = isUnheard;
    }

    /// <summary>La réaction de ce vocal, s'il est publié.</summary>
    public Guid? ReactionId { get; }

    /// <summary>Le fichier, s'il est déjà sur le téléphone (un enregistrement pas encore publié).</summary>
    public string? LocalPath { get; }

    public TimeSpan Duration { get; }

    /// <summary>« 0:42 ».</summary>
    public string DurationText => Format(Duration);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ToggleDescription))]
    public partial bool IsPlaying { get; set; }

    /// <summary>Le téléchargement avant la première écoute.</summary>
    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    /// <summary>Où en est l'écoute, de 0 à 1.</summary>
    [ObservableProperty]
    public partial double Progress { get; set; }

    /// <summary>La pastille « nouveau » : un vocal d'ami pas encore écouté.</summary>
    [ObservableProperty]
    public partial bool IsUnheard { get; set; }

    /// <summary>Ce qui a empêché l'écoute (pas de réseau…), à afficher sous le lecteur.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProblem))]
    public partial string? Problem { get; set; }

    public bool HasProblem => Problem is not null;

    /// <summary>Pour les lecteurs d'écran.</summary>
    public string ToggleDescription => IsPlaying ? "Mettre en pause" : $"Écouter le vocal de {DurationText}";

    /// <summary>« 0:42 », « 2:59 ».</summary>
    public static string Format(TimeSpan duration) =>
        string.Create(CultureInfo.InvariantCulture, $"{(int)duration.TotalMinutes}:{duration.Seconds:00}");

    /// <summary>Lecture, pause, ou reprise.</summary>
    [RelayCommand]
    private Task ToggleAsync() => _player.ToggleAsync(this);
}
