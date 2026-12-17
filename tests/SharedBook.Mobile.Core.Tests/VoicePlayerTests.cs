using SharedBook.Mobile.Core.Voices;

namespace SharedBook.Mobile.Core.Tests;

/// <summary>Écouter les vocaux : un seul à la fois, téléchargé une fois, et la pastille « nouveau » qui s'éteint.</summary>
public sealed class VoicePlayerTests : IDisposable
{
    private static readonly byte[] ManonsVoice = [1, 2, 3];
    private static readonly byte[] ChloesVoice = [4, 5, 6];

    private readonly FakeApiClient _api = new();
    private readonly TestVoices _voices;
    private readonly Guid _manonsVoiceId = Guid.NewGuid();
    private readonly Guid _chloesVoiceId = Guid.NewGuid();

    public VoicePlayerTests()
    {
        _voices = new TestVoices(_api, TimeProvider.System);
        _api.VoiceFiles[_manonsVoiceId] = ManonsVoice;
        _api.VoiceFiles[_chloesVoiceId] = ChloesVoice;
    }

    private VoicePlayer Player => _voices.Player;

    public void Dispose() => _voices.Dispose();

    [Fact]
    public async Task Toggle_AFriendsVoice_DownloadsIt_PlaysIt_AndTurnsOffItsBadge()
    {
        var note = Player.Remote(_manonsVoiceId, TimeSpan.FromSeconds(42), isUnheard: true);

        await note.ToggleCommand.ExecuteAsync(null);

        var playback = Assert.Single(_voices.Output.Opened);
        Assert.Equal(ManonsVoice, playback.Content);
        Assert.True(playback.IsPlaying);
        Assert.True(note.IsPlaying);
        Assert.False(note.IsUnheard);
        Assert.Equal([_manonsVoiceId], _api.ListenedVoices);
    }

    [Fact]
    public async Task Toggle_Again_Pauses_ThenResumesWhereItWas()
    {
        var note = Player.Remote(_manonsVoiceId, TimeSpan.FromSeconds(42), isUnheard: false);
        await note.ToggleCommand.ExecuteAsync(null);

        await note.ToggleCommand.ExecuteAsync(null);
        Assert.False(note.IsPlaying);

        await note.ToggleCommand.ExecuteAsync(null);
        Assert.True(note.IsPlaying);
        Assert.True(Assert.Single(_voices.Output.Opened).IsPlaying);
    }

    [Fact]
    public async Task Toggle_AnotherVoice_StopsTheFirstOne()
    {
        var manons = Player.Remote(_manonsVoiceId, TimeSpan.FromSeconds(42), isUnheard: false);
        var chloes = Player.Remote(_chloesVoiceId, TimeSpan.FromSeconds(12), isUnheard: false);
        await manons.ToggleCommand.ExecuteAsync(null);

        await chloes.ToggleCommand.ExecuteAsync(null);

        Assert.False(manons.IsPlaying);
        Assert.True(_voices.Output.Opened[0].IsDisposed);
        Assert.True(chloes.IsPlaying);
    }

    [Fact]
    public async Task Toggle_AVoiceAlreadyHeard_IsNotDownloadedAgain()
    {
        await Player.Remote(_manonsVoiceId, TimeSpan.FromSeconds(42), isUnheard: false).ToggleCommand.ExecuteAsync(null);
        Player.Stop();

        await Player.Remote(_manonsVoiceId, TimeSpan.FromSeconds(42), isUnheard: false).ToggleCommand.ExecuteAsync(null);

        Assert.Equal(1, _api.VoiceDownloads);
        Assert.Equal(2, _voices.Output.Opened.Count);
    }

    [Fact]
    public async Task End_OfTheVoice_ResetsThePlayer()
    {
        var note = Player.Remote(_manonsVoiceId, TimeSpan.FromSeconds(42), isUnheard: false);
        await note.ToggleCommand.ExecuteAsync(null);

        _voices.Output.Opened[0].Finish();

        Assert.False(note.IsPlaying);
        Assert.Equal(0, note.Progress);
    }

    [Fact]
    public async Task Toggle_WithoutNetwork_SaysSo_AndKeepsTheBadge()
    {
        var note = Player.Remote(_manonsVoiceId, TimeSpan.FromSeconds(42), isUnheard: true);
        _api.VoiceFailure = new HttpRequestException("Pas de réseau");

        await note.ToggleCommand.ExecuteAsync(null);

        Assert.Equal("Impossible de charger ce vocal. Vérifie ta connexion.", note.Problem);
        Assert.False(note.IsPlaying);
        Assert.True(note.IsUnheard);
        Assert.Empty(_voices.Output.Opened);
    }

    [Fact]
    public async Task Toggle_ARecordingOnThePhone_PlaysItWithoutTheApi()
    {
        var recording = _voices.Record();
        var note = Player.Local(recording, TimeSpan.FromSeconds(8));

        await note.ToggleCommand.ExecuteAsync(null);

        Assert.Equal(recording, Assert.Single(_voices.Output.Opened).FilePath);
        Assert.Equal(0, _api.VoiceDownloads);
        Assert.Empty(_api.ListenedVoices);
    }

    [Theory]
    [InlineData(0, "0:00")]
    [InlineData(42.4, "0:42")]
    [InlineData(179, "2:59")]
    public void Format_WritesMinutesAndSeconds(double seconds, string expected) =>
        Assert.Equal(expected, VoiceNote.Format(TimeSpan.FromSeconds(seconds)));
}
