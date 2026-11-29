using System.Text;

namespace MusicParser.Parsers;

/// <summary>
/// Helper wrapper autour de BinaryReader pour lire les structures MusicDB.
/// Gère les encodages spéciaux (UTF-16LE, Pascal strings, etc.)
/// </summary>
public class MusicDbReader : IDisposable
{
    private readonly BinaryReader _reader;
    private readonly long _startPosition;

    public MusicDbReader(BinaryReader reader)
    {
        _reader = reader ?? throw new ArgumentNullException(nameof(reader));
        _startPosition = _reader.BaseStream.Position;
    }

    public MusicDbReader(Stream stream) : this(new BinaryReader(stream))
    {
    }

    public long Position => _reader.BaseStream.Position;

    public long Length => _reader.BaseStream.Length;

    public long BytesRead => Position - _startPosition;

    /// <summary>
    /// Lit un entier 32-bit en petit-endian (par défaut dans MusicDB)
    /// </summary>
    public uint ReadUInt32LE()
    {
        var bytes = _reader.ReadBytes(4);
        return BitConverter.ToUInt32(bytes, 0);
    }

    /// <summary>
    /// Lit un entier 32-bit en big-endian
    /// </summary>
    public uint ReadUInt32BE()
    {
        var bytes = _reader.ReadBytes(4);
        if (BitConverter.IsLittleEndian)
            Array.Reverse(bytes);
        return BitConverter.ToUInt32(bytes, 0);
    }

    /// <summary>
    /// Lit un entier 64-bit en petit-endian
    /// </summary>
    public ulong ReadUInt64LE()
    {
        var bytes = _reader.ReadBytes(8);
        return BitConverter.ToUInt64(bytes, 0);
    }

    /// <summary>
    /// Lit un entier 16-bit en petit-endian
    /// </summary>
    public ushort ReadUInt16LE()
    {
        var bytes = _reader.ReadBytes(2);
        return BitConverter.ToUInt16(bytes, 0);
    }

    /// <summary>
    /// Lit un byte
    /// </summary>
    public byte ReadByte() => _reader.ReadByte();

    /// <summary>
    /// Lit plusieurs bytes
    /// </summary>
    public byte[] ReadBytes(int count) => _reader.ReadBytes(count);

    /// <summary>
    /// Lit un entier signé 32-bit en petit-endian
    /// </summary>
    public int ReadInt32LE()
    {
        var bytes = _reader.ReadBytes(4);
        return BitConverter.ToInt32(bytes, 0);
    }

    /// <summary>
    /// Lit une chaîne UTF-16LE de longueur fixe (terminée par null-terminator)
    /// </summary>
    public string ReadUTF16LEString(int maxLengthBytes)
    {
        var bytes = _reader.ReadBytes(maxLengthBytes);
        
        // Trouver le null-terminator (00 00 en UTF-16LE)
        int nullPos = -1;
        for (int i = 0; i < bytes.Length - 1; i += 2)
        {
            if (bytes[i] == 0 && bytes[i + 1] == 0)
            {
                nullPos = i;
                break;
            }
        }

        if (nullPos > 0)
            return Encoding.Unicode.GetString(bytes, 0, nullPos);
        else
            return Encoding.Unicode.GetString(bytes).TrimEnd('\0');
    }

    /// <summary>
    /// Lit une chaîne UTF-16LE variable avec longueur préfixe en UInt32LE
    /// </summary>
    public string ReadUTF16LEStringWithLength()
    {
        uint byteCount = ReadUInt32LE();
        if (byteCount == 0)
            return string.Empty;

        var bytes = _reader.ReadBytes((int)byteCount);
        return Encoding.Unicode.GetString(bytes).TrimEnd('\0');
    }

    /// <summary>
    /// Lit une chaîne ASCII terminée par null
    /// </summary>
    public string ReadASCIIStringUntilNull(int maxLength = 256)
    {
        var bytes = new List<byte>();
        for (int i = 0; i < maxLength; i++)
        {
            byte b = _reader.ReadByte();
            if (b == 0)
                break;
            bytes.Add(b);
        }
        return Encoding.ASCII.GetString(bytes.ToArray());
    }

    /// <summary>
    /// Lit une Pascal string (octet de longueur suivi par N caractères)
    /// </summary>
    public string ReadPascalString(Encoding? encoding = null)
    {
        encoding ??= Encoding.UTF8;
        byte length = _reader.ReadByte();
        if (length == 0)
            return string.Empty;
        return encoding.GetString(_reader.ReadBytes(length));
    }

    /// <summary>
    /// Saute N bytes
    /// </summary>
    public void SkipBytes(int count)
    {
        _reader.BaseStream.Seek(count, SeekOrigin.Current);
    }

    /// <summary>
    /// Se positionne à un offset absolu
    /// </summary>
    public void Seek(long offset, SeekOrigin origin = SeekOrigin.Begin)
    {
        _reader.BaseStream.Seek(offset, origin);
    }

    /// <summary>
    /// Lit un timestamp Apple HFS+ (secondes depuis 1904-01-01)
    /// </summary>
    public DateTime? ReadAppleTimestamp()
    {
        uint timestamp = ReadUInt32LE();
        return AppleTimestampToDateTime(timestamp);
    }

    /// <summary>
    /// Convertit un timestamp Apple HFS+ en DateTime
    /// </summary>
    public DateTime? AppleTimestampToDateTime(uint timestamp)
    {
        // 0 est invalide
        if (timestamp < 86400)  // Moins d'un jour
            return null;

        // Convertir depuis epoch Apple (1904-01-01) vers Unix (1970-01-01)
        const uint APPLE_TO_UNIX_OFFSET = 2082844800;
        
        if (timestamp < APPLE_TO_UNIX_OFFSET)
            return null;

        try
        {
            var unixTimestamp = timestamp - APPLE_TO_UNIX_OFFSET;
            return DateTimeOffset.FromUnixTimeSeconds(unixTimestamp).UtcDateTime;
        }
        catch
        {
            return null;
        }
    }


    /// <summary>
    /// Aligne la position actuelle sur un multiple de N bytes
    /// </summary>
    public void AlignTo(int alignment)
    {
        long pos = Position;
        long remainder = pos % alignment;
        if (remainder != 0)
        {
            SkipBytes(alignment - (int)remainder);
        }
    }

    /// <summary>
    /// Retourne un sous-flux pour une section
    /// </summary>
    public MemoryStream GetSubstream(uint sizeBytes)
    {
        var bytes = _reader.ReadBytes((int)sizeBytes);
        return new MemoryStream(bytes);
    }

    public void Dispose()
    {
        _reader?.Dispose();
    }
}
