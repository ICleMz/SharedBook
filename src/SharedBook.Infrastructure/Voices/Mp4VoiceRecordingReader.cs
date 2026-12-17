using System.Buffers.Binary;
using System.Text;
using SharedBook.Application.Reactions;

namespace SharedBook.Infrastructure.Voices;

/// <summary>
/// Lit la durée d'un vocal dans son fichier MP4 (<c>.m4a</c>), sans bibliothèque.
/// </summary>
/// <remarks>
/// Un fichier MP4 est une suite de « boîtes » : 4 octets de taille, 4 lettres de type, puis le contenu,
/// lui-même fait de boîtes pour certaines d'entre elles. On vérifie :
/// <list type="bullet">
/// <item>la boîte <c>ftyp</c> en tête : c'est bien un fichier MP4 ;</item>
/// <item><c>moov/mvhd</c> : l'échelle de temps et la durée de l'enregistrement ;</item>
/// <item><c>moov/trak/mdia/hdlr</c> de type <c>soun</c> : il contient bien une piste audio.</item>
/// </list>
/// La boîte <c>moov</c> peut être au début ou à la fin du fichier (le micro d'Android l'écrit à la fin) :
/// on saute simplement les autres, sans les lire.
/// </remarks>
internal sealed class Mp4VoiceRecordingReader : IVoiceRecordingReader
{
    // Garde-fou contre un fichier piégé : un vrai vocal n'a que quelques boîtes par niveau.
    private const int MaxBoxesPerLevel = 1000;

    public TimeSpan? ReadDuration(Stream recording)
    {
        ArgumentNullException.ThrowIfNull(recording);

        try
        {
            return Read(recording);
        }
        catch (Exception exception) when (exception is EndOfStreamException or InvalidDataException)
        {
            return null;
        }
    }

    private static TimeSpan? Read(Stream stream)
    {
        var topLevel = ReadBoxes(stream, 0, stream.Length);
        if (topLevel.Count == 0 || topLevel[0].Type != "ftyp")
        {
            return null;
        }

        if (topLevel.FirstOrDefault(box => box.Type == "moov") is not { } movie)
        {
            return null;
        }

        var movieBoxes = ReadBoxes(stream, movie.ContentStart, movie.End);
        if (movieBoxes.FirstOrDefault(box => box.Type == "mvhd") is not { } header || !HasAudioTrack(stream, movieBoxes))
        {
            return null;
        }

        var (timescale, duration) = ReadMovieHeader(stream, header);
        return timescale == 0 ? null : TimeSpan.FromMilliseconds(duration * 1000.0 / timescale);
    }

    /// <summary>Une piste (trak) dont le média (mdia) est déclaré comme du son par son gestionnaire (hdlr).</summary>
    private static bool HasAudioTrack(Stream stream, IReadOnlyList<Box> movieBoxes) =>
        movieBoxes
            .Where(box => box.Type == "trak")
            .SelectMany(track => ReadBoxes(stream, track.ContentStart, track.End).Where(box => box.Type == "mdia"))
            .SelectMany(media => ReadBoxes(stream, media.ContentStart, media.End).Where(box => box.Type == "hdlr"))
            .Any(handler => ReadHandlerType(stream, handler) == "soun");

    /// <summary>
    /// mvhd : version (1 octet) et drapeaux (3), dates de création et de modification, échelle de temps, durée.
    /// En version 1, les dates et la durée tiennent sur 8 octets au lieu de 4.
    /// </summary>
    private static (uint Timescale, ulong Duration) ReadMovieHeader(Stream stream, Box header)
    {
        stream.Position = header.ContentStart;
        var version = ReadBytes(stream, 4)[0];

        if (version == 1)
        {
            stream.Position += 16;
            return (ReadUInt32(stream), BinaryPrimitives.ReadUInt64BigEndian(ReadBytes(stream, 8)));
        }

        stream.Position += 8;
        return (ReadUInt32(stream), ReadUInt32(stream));
    }

    /// <summary>hdlr : version et drapeaux (4 octets), un champ réservé (4), puis le type de média (« soun », « vide »…).</summary>
    private static string ReadHandlerType(Stream stream, Box handler)
    {
        stream.Position = handler.ContentStart + 8;
        return Encoding.ASCII.GetString(ReadBytes(stream, 4));
    }

    /// <summary>Les boîtes qui se suivent entre ces deux positions du fichier.</summary>
    private static List<Box> ReadBoxes(Stream stream, long start, long end)
    {
        var boxes = new List<Box>();
        var position = start;

        while (position + 8 <= end)
        {
            if (boxes.Count == MaxBoxesPerLevel)
            {
                throw new InvalidDataException("Trop de boîtes MP4.");
            }

            stream.Position = position;
            var size = (long)ReadUInt32(stream);
            var type = Encoding.ASCII.GetString(ReadBytes(stream, 4));
            var headerSize = 8L;

            // Taille 1 : la vraie taille suit, sur 8 octets. Taille 0 : la boîte va jusqu'à la fin.
            if (size == 1)
            {
                size = checked((long)BinaryPrimitives.ReadUInt64BigEndian(ReadBytes(stream, 8)));
                headerSize = 16;
            }
            else if (size == 0)
            {
                size = end - position;
            }

            if (size < headerSize || position + size > end)
            {
                throw new InvalidDataException($"Boîte MP4 « {type} » de taille invalide.");
            }

            boxes.Add(new Box(type, position + headerSize, position + size));
            position += size;
        }

        return boxes;
    }

    private static uint ReadUInt32(Stream stream) => BinaryPrimitives.ReadUInt32BigEndian(ReadBytes(stream, 4));

    private static byte[] ReadBytes(Stream stream, int count)
    {
        var buffer = new byte[count];
        stream.ReadExactly(buffer);
        return buffer;
    }

    /// <param name="ContentStart">Où commence le contenu, après l'en-tête de la boîte.</param>
    /// <param name="End">Où finit la boîte (exclu).</param>
    private sealed record Box(string Type, long ContentStart, long End);
}
