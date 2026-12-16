using SharedBook.Domain.Common;
using SharedBook.Domain.Reactions;

namespace SharedBook.Domain.Tests.Reactions;

public sealed class ReactionContentTests
{
    [Fact]
    public void TextContent_IsTrimmed()
    {
        var content = new TextContent("  Je n'en reviens pas !  ");

        Assert.Equal("Je n'en reviens pas !", content.Text);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void TextContent_Empty_Throws(string text)
    {
        Assert.Throws<DomainException>(() => new TextContent(text));
    }

    [Fact]
    public void TextContent_AtMaxLength_IsAccepted()
    {
        var content = new TextContent(new string('a', TextContent.MaxLength));

        Assert.Equal(TextContent.MaxLength, content.Text.Length);
    }

    [Fact]
    public void TextContent_TooLong_Throws()
    {
        Assert.Throws<DomainException>(() => new TextContent(new string('a', TextContent.MaxLength + 1)));
    }

    [Theory]
    [InlineData(1)]   // une seconde
    [InlineData(180)] // exactement 3 minutes
    public void VoiceContent_WithinLimits_IsAccepted(int seconds)
    {
        var content = new VoiceContent(TimeSpan.FromSeconds(seconds));

        Assert.Equal(TimeSpan.FromSeconds(seconds), content.Duration);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(181)] // 3 minutes et 1 seconde
    public void VoiceContent_OutOfLimits_Throws(int seconds)
    {
        Assert.Throws<DomainException>(() => new VoiceContent(TimeSpan.FromSeconds(seconds)));
    }

    [Fact]
    public void EmotionContent_UnknownEmotion_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new EmotionContent((Emotion)42));
    }
}
