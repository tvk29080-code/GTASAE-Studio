namespace GTASAE_Studio.Formats;

public sealed record RenderWareChunk(uint Type, uint Length, uint Version, long DataOffset);

public static class RenderWareParser
{
    public static IReadOnlyList<RenderWareChunk> ReadTopLevelChunks(string filePath)
    {
        using var stream = File.OpenRead(filePath);
        using var reader = new BinaryReader(stream);
        var chunks = new List<RenderWareChunk>();
        while (stream.Position + 12 <= stream.Length)
        {
            long header = stream.Position;
            uint type = reader.ReadUInt32();
            uint length = reader.ReadUInt32();
            uint version = reader.ReadUInt32();
            if (length > stream.Length - stream.Position)
                throw new InvalidDataException($"RenderWare chunk at {header} exceeds file length.");
            chunks.Add(new RenderWareChunk(type, length, version, stream.Position));
            stream.Position += length;
        }
        if (stream.Position != stream.Length)
            throw new InvalidDataException("Trailing bytes do not form a complete RenderWare chunk header.");
        return chunks;
    }
}
