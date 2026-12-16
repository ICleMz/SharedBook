namespace SharedBook.Domain.Reactions;

/// <summary>
/// Les émotions proposées en réaction rapide. L'app les affiche sous forme d'emoji.
/// Une liste fermée plutôt que n'importe quel emoji : on pourra compter les réactions par émotion
/// (la future courbe des émotions du livre).
/// </summary>
public enum Emotion
{
    /// <summary>❤️</summary>
    Love,

    /// <summary>😂</summary>
    Laugh,

    /// <summary>😱</summary>
    Shock,

    /// <summary>😭</summary>
    Sadness,

    /// <summary>😡</summary>
    Anger,
}
