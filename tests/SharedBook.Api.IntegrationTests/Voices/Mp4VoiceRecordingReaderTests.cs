using System.Text;
using SharedBook.Infrastructure.Voices;

namespace SharedBook.Api.IntegrationTests.Voices;

public sealed class Mp4VoiceRecordingReaderTests
{
    private static readonly TimeSpan Duration = TimeSpan.FromSeconds(42.5);

    private readonly Mp4VoiceRecordingReader _reader = new();

    [Theory]
    [InlineData(false, (byte)0, false)]
    [InlineData(true, (byte)0, false)] // la description après le son, comme sur Android
    [InlineData(false, (byte)1, false)] // une durée écrite sur 8 octets
    [InlineData(true, (byte)0, true)] // une boîte dont la taille est écrite sur 8 octets
    public void ReadDuration_ReadsItFromTheFile(bool movieAtEnd, byte version, bool largeSoundBox)
    {
        var recording = TestRecordings.M4a(Duration, movieAtEnd, version, largeSoundBox: largeSoundBox);

        var duration = ReadDuration(recording);

        Assert.NotNull(duration);
        Assert.Equal(Duration.TotalMilliseconds, duration.Value.TotalMilliseconds, tolerance: 1);
    }

    [Fact]
    public void ReadDuration_WithoutASoundTrack_IsNull() =>
        Assert.Null(ReadDuration(TestRecordings.M4a(Duration, handlerType: "vide")));

    [Fact]
    public void ReadDuration_NotAnMp4File_IsNull() =>
        Assert.Null(ReadDuration(Encoding.UTF8.GetBytes("Ceci n'est pas un vocal, mais un texte assez long pour ressembler à un fichier.")));

    [Fact]
    public void ReadDuration_EmptyFile_IsNull() =>
        Assert.Null(ReadDuration([]));

    [Fact]
    public void ReadDuration_TruncatedFile_IsNull()
    {
        var recording = TestRecordings.M4a(Duration, movieAtEnd: true);

        Assert.Null(ReadDuration(recording[..^40]));
    }

    [Fact]
    public void ReadDuration_BoxLargerThanTheFile_IsNull()
    {
        var recording = TestRecordings.M4a(Duration);
        recording[0] = 0x7F; // la taille de la première boîte dépasse maintenant de loin le fichier

        Assert.Null(ReadDuration(recording));
    }

    private TimeSpan? ReadDuration(byte[] recording)
    {
        using var stream = new MemoryStream(recording);
        return _reader.ReadDuration(stream);
    }
}
