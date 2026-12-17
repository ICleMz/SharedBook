using System.Buffers.Binary;
using System.Text;

namespace SharedBook.Api.IntegrationTests.Voices;

/// <summary>
/// De petits fichiers MP4 audio fabriqués à la main : les boîtes que lit l'API (ftyp, moov/mvhd, la piste son),
/// puis quelques octets à la place du son. Assez pour tester la lecture de la durée sans micro ni fichier binaire dans le dépôt.
/// </summary>
internal static class TestRecordings
{
    private const uint Timescale = 44_100;

    /// <param name="duration">La durée écrite dans l'en-tête.</param>
    /// <param name="movieAtEnd">La description (moov) après le son, comme l'écrit le micro d'Android.</param>
    /// <param name="version">La version de l'en-tête mvhd : 1 écrit la durée sur 8 octets.</param>
    /// <param name="handlerType">Le type de la piste : « soun » pour du son, « vide » pour de la vidéo.</param>
    /// <param name="largeSoundBox">La boîte du son écrite avec une taille sur 8 octets.</param>
    public static byte[] M4a(
        TimeSpan duration,
        bool movieAtEnd = false,
        byte version = 0,
        string handlerType = "soun",
        bool largeSoundBox = false)
    {
        var ticks = (ulong)Math.Round(duration.TotalSeconds * Timescale);

        var fileType = Box("ftyp", Ascii("M4A "), UInt32(0), Ascii("M4A "), Ascii("mp42"), Ascii("isom"));
        var movieHeader = version == 1
            ? Box("mvhd", [1, 0, 0, 0], UInt64(0), UInt64(0), UInt32(Timescale), UInt64(ticks), new byte[80])
            : Box("mvhd", [0, 0, 0, 0], UInt32(0), UInt32(0), UInt32(Timescale), UInt32((uint)ticks), new byte[80]);
        var handler = Box("hdlr", new byte[4], new byte[4], Ascii(handlerType), new byte[12], Ascii("SoundHandler\0"));
        var track = Box("trak", Box("tkhd", new byte[84]), Box("mdia", Box("mdhd", new byte[24]), handler));
        var movie = Box("moov", movieHeader, track);

        var sound = Enumerable.Repeat((byte)0x21, 2048).ToArray();
        var soundBox = largeSoundBox ? LargeBox("mdat", sound) : Box("mdat", sound);

        return movieAtEnd ? [.. fileType, .. soundBox, .. movie] : [.. fileType, .. movie, .. soundBox];
    }

    private static byte[] Box(string type, params byte[][] parts)
    {
        var content = parts.SelectMany(part => part).ToArray();
        return [.. UInt32((uint)(8 + content.Length)), .. Ascii(type), .. content];
    }

    /// <summary>Une boîte dont la taille est écrite sur 8 octets, après le type (la taille sur 4 octets vaut alors 1).</summary>
    private static byte[] LargeBox(string type, byte[] content) =>
        [.. UInt32(1), .. Ascii(type), .. UInt64((ulong)(16 + content.Length)), .. content];

    private static byte[] Ascii(string text) => Encoding.ASCII.GetBytes(text);

    private static byte[] UInt32(uint value)
    {
        var bytes = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
        return bytes;
    }

    private static byte[] UInt64(ulong value)
    {
        var bytes = new byte[8];
        BinaryPrimitives.WriteUInt64BigEndian(bytes, value);
        return bytes;
    }
}
