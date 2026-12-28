using System.IO.Compression;

// Builds assets/autoflicker.ico: a rounded violet tile with a white pointer and a click spark.
// Runs on any OS with .NET 8, so the icon exists before the Windows build starts.

var sizes = new[] { 16, 24, 32, 48, 64, 128, 256 };
var output = args.Length > 0 ? args[0] : Path.Combine("assets", "autoflicker.ico");
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);

var pngs = new List<(int Size, byte[] Data)>();
foreach (var size in sizes)
{
    pngs.Add((size, MakePng(size)));
}

WriteIco(output, pngs);
Console.WriteLine($"Wrote {output} with {pngs.Count} sizes.");

static byte[] MakePng(int size)
{
    var pixels = new byte[size * size * 4];

    // Pointer outline (0..1 space), classic arrow with a tail.
    var arrow = new (double X, double Y)[]
    {
        (0.34, 0.20), (0.34, 0.80), (0.46, 0.66), (0.55, 0.86),
        (0.63, 0.82), (0.54, 0.62), (0.70, 0.62),
    };

    for (var y = 0; y < size; y++)
    {
        for (var x = 0; x < size; x++)
        {
            var u = (x + 0.5) / size;
            var v = (y + 0.5) / size;
            var index = (y * size + x) * 4;

            // Rounded tile coverage with a 1 px soft edge.
            var radius = 0.23;
            var dx = Math.Max(Math.Abs(u - 0.5) - (0.5 - radius), 0);
            var dy = Math.Max(Math.Abs(v - 0.5) - (0.5 - radius), 0);
            var distance = Math.Sqrt(dx * dx + dy * dy) - radius;
            var tile = Math.Clamp(0.5 - distance * size, 0, 1);
            if (tile <= 0) continue;

            // Violet gradient from top to bottom.
            var t = v;
            var r = (byte)(0xA8 + (0x5B - 0xA8) * t);
            var g = (byte)(0x88 + (0x3D - 0x88) * t);
            var b = (byte)(0xFF + (0xC8 - 0xFF) * t);

            // Use a lighter top-left highlight.
            if (u + v < 1.0) { r = (byte)Math.Min(255, r + 12); g = (byte)Math.Min(255, g + 8); }
            var alpha = (byte)(255 * tile);

            // White pointer with a small cover of anti-aliasing samples.
            var inside = 0;
            for (var sy = 0; sy < 3; sy++)
            {
                for (var sx = 0; sx < 3; sx++)
                {
                    var px = u + (sx - 1) * 0.34 / size;
                    var py = v + (sy - 1) * 0.34 / size;
                    if (InPolygon(arrow, px, py)) inside++;
                }
            }

            var arrowCover = inside / 9.0;
            if (arrowCover > 0)
            {
                r = (byte)(r + (255 - r) * arrowCover);
                g = (byte)(g + (255 - g) * arrowCover);
                b = (byte)(b + (255 - b) * arrowCover);
            }

            // Spark ring at the top right.
            if (size >= 24)
            {
                var ringDistance = Math.Abs(Math.Sqrt(Math.Pow(u - 0.74, 2) + Math.Pow(v - 0.27, 2)) - 0.10);
                var ring = Math.Clamp(0.022 / 0.9 - ringDistance * size * 0.9, 0, 1);
                if (ring > 0)
                {
                    r = (byte)(r + (255 - r) * ring * 0.85);
                    g = (byte)(g + (255 - g) * ring * 0.85);
                    b = (byte)(b + (255 - b) * ring * 0.85);
                }
            }

            pixels[index] = r;
            pixels[index + 1] = g;
            pixels[index + 2] = b;
            pixels[index + 3] = alpha;
        }
    }

    return EncodePng(size, size, pixels);
}

static bool InPolygon((double X, double Y)[] polygon, double x, double y)
{
    var inside = false;
    for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
    {
        var xi = polygon[i].X; var yi = polygon[i].Y;
        var xj = polygon[j].X; var yj = polygon[j].Y;
        var intersects = ((yi > y) != (yj > y)) && (x < (xj - xi) * (y - yi) / (yj - yi) + xi);
        if (intersects) inside = !inside;
    }
    return inside;
}

static byte[] EncodePng(int width, int height, byte[] rgba)
{
    using var output = new MemoryStream();
    output.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });

    var header = new byte[13];
    WriteBigEndian(header, 0, width);
    WriteBigEndian(header, 4, height);
    header[8] = 8;   // bit depth
    header[9] = 6;   // RGBA
    header[10] = 0;  // deflate
    header[11] = 0;  // adaptive filtering
    header[12] = 0;  // no interlace
    WriteChunk(output, "IHDR", header);

    var raw = new byte[height * (1 + width * 4)];
    for (var y = 0; y < height; y++)
    {
        var rowStart = y * (1 + width * 4);
        raw[rowStart] = 0; // filter none
        Array.Copy(rgba, y * width * 4, raw, rowStart + 1, width * 4);
    }

    using var compressed = new MemoryStream();
    using (var zlib = new ZLibStream(compressed, CompressionLevel.SmallestSize, leaveOpen: true))
    {
        zlib.Write(raw, 0, raw.Length);
    }
    WriteChunk(output, "IDAT", compressed.ToArray());
    WriteChunk(output, "IEND", Array.Empty<byte>());

    return output.ToArray();
}

static void WriteChunk(Stream stream, string type, byte[] data)
{
    var length = new byte[4];
    WriteBigEndian(length, 0, data.Length);
    stream.Write(length);
    var typeBytes = System.Text.Encoding.ASCII.GetBytes(type);
    stream.Write(typeBytes);
    stream.Write(data);

    var crc = Crc32(typeBytes, data);
    var crcBytes = new byte[4];
    WriteBigEndian(crcBytes, 0, (int)crc);
    stream.Write(crcBytes);
}

static void WriteBigEndian(byte[] buffer, int offset, int value)
{
    buffer[offset] = (byte)(value >> 24);
    buffer[offset + 1] = (byte)(value >> 16);
    buffer[offset + 2] = (byte)(value >> 8);
    buffer[offset + 3] = (byte)value;
}

static uint Crc32(byte[] first, byte[] second)
{
    var table = CrcTable.Value;
    uint crc = 0xFFFFFFFF;
    foreach (var b in first) crc = table[(crc ^ b) & 0xFF] ^ (crc >> 8);
    foreach (var b in second) crc = table[(crc ^ b) & 0xFF] ^ (crc >> 8);
    return crc ^ 0xFFFFFFFF;
}

static void WriteIco(string path, List<(int Size, byte[] Data)> images)
{
    using var stream = File.Create(path);
    using var writer = new BinaryWriter(stream);

    writer.Write((ushort)0);            // reserved
    writer.Write((ushort)1);            // type: icon
    writer.Write((ushort)images.Count);

    var offset = 6 + images.Count * 16;
    foreach (var (size, data) in images)
    {
        writer.Write((byte)(size >= 256 ? 0 : size));
        writer.Write((byte)(size >= 256 ? 0 : size));
        writer.Write((byte)0);          // palette colours
        writer.Write((byte)0);          // reserved
        writer.Write((ushort)1);        // colour planes
        writer.Write((ushort)32);       // bits per pixel
        writer.Write(data.Length);
        writer.Write(offset);
        offset += data.Length;
    }

    foreach (var (_, data) in images) writer.Write(data);
}

static class CrcTable
{
    public static readonly uint[] Value = Build();

    private static uint[] Build()
    {
        var table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            var c = n;
            for (var k = 0; k < 8; k++)
                c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;
            table[n] = c;
        }
        return table;
    }
}
