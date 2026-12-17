namespace SharedBook.Domain.Readings;

/// <summary>
/// Ce que le lecteur accepte de voir, à l'avance, des réactions placées plus loin que lui dans le livre.
/// Le contenu d'une réaction reste caché jusqu'à la fin de son chapitre, sauf en mode <see cref="Everything"/>.
/// </summary>
public enum ReadingMode
{
    /// <summary>Rien : on découvre les réactions en terminant leur chapitre.</summary>
    Surprise,

    /// <summary>
    /// Où sont les réactions (le chapitre, l'ami, et s'il s'agit d'un vocal), sans leur contenu :
    /// on sait où s'arrêter pour les découvrir au bon moment. C'est le mode par défaut.
    /// </summary>
    Landmarks,

    /// <summary>Tout, contenu compris : pour une relecture, ou un lecteur que le spoil ne gêne pas.</summary>
    Everything,
}
