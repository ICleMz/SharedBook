using SharedBook.Contracts.Reactions;
using SharedBook.Mobile.Core.ViewModels;

namespace SharedBook.Mobile.Core.Tests;

/// <summary>Réagir par un vocal : appui, appui, réécoute, puis publication par la file d'attente.</summary>
public sealed partial class ReactViewModelTests
{
    [Fact]
    public async Task Voice_TapThenTapAgain_RecordsAVoiceToListenAgain()
    {
        await StartVoiceAsync();
        Assert.True(_viewModel.IsRecording);
        Assert.True(_voices.Recorder.IsRecording);

        _time.Now += TimeSpan.FromSeconds(12);
        await _viewModel.ToggleRecordingCommand.ExecuteAsync(null);

        Assert.False(_viewModel.IsRecording);
        Assert.False(_voices.Recorder.IsRecording);
        var recording = _viewModel.Recording;
        Assert.NotNull(recording);
        Assert.Equal(TimeSpan.FromSeconds(12), recording.Duration);
        Assert.Equal(_voices.Recorder.FilePath, recording.LocalPath);

        await recording.ToggleCommand.ExecuteAsync(null);
        Assert.Equal(_voices.Recorder.FilePath, Assert.Single(_voices.Output.Opened).FilePath);
    }

    [Fact]
    public async Task Voice_MicrophoneRefused_SaysWhy()
    {
        _voices.Recorder.PermissionGranted = false;

        await StartVoiceAsync();

        Assert.False(_viewModel.IsRecording);
        Assert.Contains("micro", _viewModel.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Voice_StopsByItself_JustBeforeThreeMinutes()
    {
        await StartVoiceAsync();

        _time.Now += TimeSpan.FromMinutes(4);
        await WaitUntilAsync(() => !_viewModel.IsRecording);

        Assert.Equal(ReactViewModel.MaxRecordingDuration, _viewModel.Recording?.Duration);
        Assert.True(ReactViewModel.MaxRecordingDuration < VoiceRecordings.MaxDuration);
    }

    [Fact]
    public async Task Voice_Restart_ErasesTheRecording()
    {
        var recordingPath = await RecordAsync();

        _viewModel.RestartRecordingCommand.Execute(null);

        Assert.Null(_viewModel.Recording);
        Assert.True(_viewModel.IsReadyToRecord);
        Assert.False(File.Exists(recordingPath));
    }

    [Fact]
    public async Task Voice_Publish_SendsItToTheChosenChapter_ThroughTheQueue()
    {
        await RecordAsync();
        _viewModel.SelectChapterCommand.Execute(_viewModel.Chapters[0]);
        _viewModel.KeepPrivateCommand.Execute(null);

        await _viewModel.PublishCommand.ExecuteAsync(null);

        var posted = Assert.Single(_api.PostedVoices);
        Assert.Equal((_bookId, 7, ReactionVisibility.Private), (posted.BookId, posted.Chapter, posted.Visibility));
        Assert.Equal(FakeVoiceRecorder.Sound, posted.Recording);
        Assert.Empty(await _voices.Outbox.ListAsync());
        Assert.Empty(_dialogs.Alerts);
        Assert.Equal(["back"], _navigator.Visited);
    }

    [Fact]
    public async Task Voice_PublishWithoutNetwork_KeepsTheVoice_AndSaysItWillLeaveLater()
    {
        await RecordAsync();
        _api.VoiceFailure = new HttpRequestException("Pas de réseau");

        await _viewModel.PublishCommand.ExecuteAsync(null);

        var waiting = Assert.Single(await _voices.Outbox.ListAsync());
        Assert.Equal(8, waiting.Chapter);
        Assert.Equal(_api.Me.Id, waiting.AuthorId);
        Assert.Equal(["Vocal en attente"], _dialogs.Alerts);
        Assert.Equal(["back"], _navigator.Visited);
    }

    [Fact]
    public async Task Voice_PublishBeforeRecording_AsksForTheVoice()
    {
        await _viewModel.LoadAsync();
        await _viewModel.ShowVoiceCommand.ExecuteAsync(null);

        await _viewModel.PublishCommand.ExecuteAsync(null);

        Assert.Equal("Enregistre d'abord ton vocal.", _viewModel.ErrorMessage);
        Assert.Empty(_navigator.Visited);
    }

    [Fact]
    public async Task Leave_WithoutPublishing_StopsTheMicrophone_AndErasesTheRecording()
    {
        await StartVoiceAsync();
        var recordingPath = _voices.Recorder.FilePath!;

        await _viewModel.LeaveAsync();

        Assert.False(_voices.Recorder.IsRecording);
        Assert.False(File.Exists(recordingPath));
    }

    private async Task StartVoiceAsync()
    {
        await _viewModel.LoadAsync();
        await _viewModel.ShowVoiceCommand.ExecuteAsync(null);
        await _viewModel.ToggleRecordingCommand.ExecuteAsync(null);
    }

    /// <summary>Enregistre un vocal de 12 secondes, et renvoie le chemin de son fichier.</summary>
    private async Task<string> RecordAsync()
    {
        await StartVoiceAsync();
        _time.Now += TimeSpan.FromSeconds(12);
        await _viewModel.ToggleRecordingCommand.ExecuteAsync(null);
        return _voices.Recorder.FilePath!;
    }

    /// <summary>Le compteur de l'enregistrement tourne quatre fois par seconde : on lui laisse le temps de réagir.</summary>
    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (var attempt = 0; attempt < 40 && !condition(); attempt++)
        {
            await Task.Delay(50, TestData.Cancellation);
        }

        Assert.True(condition());
    }
}
