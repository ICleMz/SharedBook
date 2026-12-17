using ContractEmotion = SharedBook.Contracts.Reactions.Emotion;
using ContractReadingMode = SharedBook.Contracts.Readings.ReadingMode;
using ContractVisibility = SharedBook.Contracts.Reactions.ReactionVisibility;
using DomainEmotion = SharedBook.Domain.Reactions.Emotion;
using DomainReadingMode = SharedBook.Domain.Readings.ReadingMode;
using DomainVisibility = SharedBook.Domain.Reactions.ReactionVisibility;

namespace SharedBook.ArchitectureTests;

/// <summary>
/// Les objets d'échange (Contracts) copient certaines énumérations du Domain, et l'API passe de l'une à l'autre par le nom.
/// Si on ajoute une émotion d'un côté en oubliant l'autre, ces tests le signalent.
/// </summary>
public sealed class ContractConsistencyTests
{
    [Fact]
    public void Emotions_MatchTheDomain() =>
        Assert.Equal(Enum.GetNames<DomainEmotion>(), Enum.GetNames<ContractEmotion>());

    [Fact]
    public void Visibilities_MatchTheDomain() =>
        Assert.Equal(Enum.GetNames<DomainVisibility>(), Enum.GetNames<ContractVisibility>());

    [Fact]
    public void ReadingModes_MatchTheDomain() =>
        Assert.Equal(Enum.GetNames<DomainReadingMode>(), Enum.GetNames<ContractReadingMode>());

    /// <summary>L'app arrête l'enregistrement d'après la limite des Contracts ; c'est celle du Domain que l'API applique.</summary>
    [Fact]
    public void VoiceMaxDuration_MatchesTheDomain() =>
        Assert.Equal(Domain.Reactions.VoiceContent.MaxDuration, Contracts.Reactions.VoiceRecordings.MaxDuration);
}
