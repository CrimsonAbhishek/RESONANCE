using System.Buffers.Binary;
using System.Text;
using System.Threading;

// Parse only bounded metadata containers. Never search compressed audio for magic bytes.
sealed class Tags
{
    const int Limit = 12582912;
    public BitmapSource Image { get; private set; }
    public string Origin { get; private set; } = "";
    public string Words { get; private set; }
    public int Tempo {get;private set;}
    void ParseTempo(string raw)
    {
        if(int.TryParse(raw.Trim('\0','\ufeff',' '),out int bpm)&&bpm is >=30 and <=260)Tempo=bpm;
    }
    int priority, attempts, budget = 24 * 1024 * 1024, blocks = 4096;
    CancellationToken cancellation;
    int side;
    static int Big(ReadOnlySpan<byte> b) => BinaryPrimitives.ReadInt32BigEndian(b);
    static int Safe(ReadOnlySpan<byte> b) => (b[0] << 21) | (b[1] << 14) | (b[2] << 7) | b[3];
    void Cover(ReadOnlySpan<byte> data, int type, string origin)
    {
        var rank = type == 3 ? 2 : type == 0 ? 1 : 0;
        if (rank == 0 || rank < priority || attempts++ >= 6 || data.Length is < 12 or > Limit) return;
        var bmp = Media.DecodeImage(data.ToArray(), side);
        if (bmp == null || rank == priority && Image != null && (long)bmp.PixelWidth * bmp.PixelHeight <= (long)Image.PixelWidth * Image.PixelHeight) return;
        Image = bmp; Origin = origin; priority = rank;
    }
    static int After(ReadOnlySpan<byte> data, int start, int size)
    {
        for (int i = start; i + size <= data.Length; i += size) if (data[i] == 0 && (size == 1 || data[i + 1] == 0)) return i + size;
        throw new InvalidDataException();
    }
    void Frame(ReadOnlySpan<byte> b, bool art)
    {
        int enc = b[0], unit = enc is 1 or 2 ? 2 : 1;
        if (art)
        {
            int k = After(b, 1, 1);
            int p = After(b, k + 1, unit);
            Cover(b[p..], b[k], "ID3 · APIC");
        }
        else if (b.Length < 262144)
        {
            var text = b[After(b, 4, unit)..];
            var codec = enc switch { 0 => Encoding.Latin1, 1 when text.StartsWith(new byte[] { 254, 255 }) => Encoding.BigEndianUnicode, 1 => Encoding.Unicode, 2 => Encoding.BigEndianUnicode, _ => Encoding.UTF8 };
            Words = codec.GetString(text).Trim('\0', '\ufeff');
        }
    }
    void Id3(Stream file, byte[] header)
    {
        int ver = header[3]; if (ver is not (3 or 4) || (header[5] & 128) != 0) return;
        long end = Math.Min(file.Length, 10L + Safe(header.AsSpan(6)));
        if ((header[5] & 64) != 0) { var h = Bytes(file, 4); file.Position = ver == 3 ? 14L + Big(h) : 10L + Safe(h); }
        while (file.Position + 10 <= end && blocks-- > 0)
        {
            var h = Bytes(file, 10); int n = ver == 4 ? Safe(h.AsSpan(4)) : Big(h.AsSpan(4));
            if (n < 1 || file.Position + n > end) break;
            string tag = Encoding.ASCII.GetString(h, 0, 4);
            if (tag is "APIC" or "USLT" && n <= Limit + 4096 && h[9] == 0) Frame(Bytes(file, n), tag == "APIC");
            else if(tag=="TBPM" && n is >1 and <=32 && h[9]==0){
                var field=Bytes(file,n);
                var encoding=field[0] switch {1 when n>2&&field[1]==254=>Encoding.BigEndianUnicode,1=>Encoding.Unicode,2=>Encoding.BigEndianUnicode,_=>Encoding.UTF8};
                ParseTempo(encoding.GetString(field,1,n-1));
            }
            else file.Position += n;
        }
    }
    void Flac(Stream f)
    {
        f.Position = 4;
        while (blocks-- > 0)
        {
            var h = Bytes(f, 4); int n = Big(h) & 0xffffff;
            if ((h[0] & 127) == 6 && n <= Limit + 4096)
            {
                var b = Bytes(f, n).AsSpan(); int p = 8 + Big(b[4..]); p += 4 + Big(b[p..]) + 16;
                Cover(b.Slice(p + 4, Big(b[p..])), Big(b), "FLAC · Picture");
            }
            else if ((h[0] & 127) == 4 && n <= 524288)
            {
                var b = Bytes(f, n).AsSpan();
                int p = 4 + BinaryPrimitives.ReadInt32LittleEndian(b);
                int count = BinaryPrimitives.ReadInt32LittleEndian(b[p..]); p += 4;
                for (int i = 0; i < Math.Min(512, count); i++)
                {
                    int size = BinaryPrimitives.ReadInt32LittleEndian(b[p..]); p += 4;
                    string pair = Encoding.UTF8.GetString(b.Slice(p, size)); p += size;
                    if (pair.StartsWith("BPM=",StringComparison.OrdinalIgnoreCase)&&size<=32)ParseTempo(pair[4..]);
                    if (pair.StartsWith("LYRICS=", StringComparison.OrdinalIgnoreCase) && size <= 262144) Words = pair[7..];
                }
            }
            else f.Position += n;
            if ((h[0] & 128) != 0) return;
        }
    }
    void Atoms(Stream f, long end, string parent = "", int depth = 0)
    {
        while (depth < 9 && f.Position + 8 <= end && blocks-- > 0)
        {
            long pos = f.Position; var header = Bytes(f, 8);
            string name = Encoding.Latin1.GetString(header, 4, 4);
            long size = BinaryPrimitives.ReadUInt32BigEndian(header);
            if (size == 1) size = BinaryPrimitives.ReadInt64BigEndian(Bytes(f, 8));
            if (size < f.Position - pos || size > end - pos) return;
            long stop = pos + size;
            if (name is "moov" or "udta" or "meta" or "ilst" or "covr" or "©lyr" or "tmpo")
            {
                if (name == "meta") f.Position += 4;
                Atoms(f, stop, name, depth + 1);
            }
            else if (name == "data" && parent is "covr" or "©lyr" or "tmpo")
            {
                long n = stop - f.Position - 8;
                if (n is > 0 and <= Limit)
                {
                    f.Position += 8;
                    if (parent == "covr") Cover(Bytes(f, (int)n), 3, "M4A · covr");
                    else if(parent=="tmpo"){
                        if(n==2&&BinaryPrimitives.ReadUInt16BigEndian(Bytes(f,2)) is var bpm && bpm is >=30 and <=260)Tempo=bpm;
                    }
                    else if (n <= 262144) Words = Encoding.UTF8.GetString(Bytes(f, (int)n));
                }
            }
            f.Position = stop;
        }
    }
    byte[] Bytes(Stream f, int n)
    {
        cancellation.ThrowIfCancellationRequested();
        if (n < 0 || (budget -= n) < 0 || n > f.Length - f.Position) throw new InvalidDataException();
        byte[] b = new byte[n]; f.ReadExactly(b); return b;
    }
    public static Tags Read(string file, CancellationToken token, int pixels = int.MaxValue)
    {
        var result = new Tags { cancellation = token, side = pixels };
        try
        {
            using var f = File.OpenRead(file); var h = result.Bytes(f, 10);
            if (h.AsSpan().StartsWith("ID3"u8)) result.Id3(f, h);
            else if (h.AsSpan().StartsWith("fLaC"u8)) result.Flac(f);
            else if (h.AsSpan(4).StartsWith("ftyp"u8)) { f.Position = 0; result.Atoms(f, f.Length); }
        }
        catch (Exception e) when (e is not OperationCanceledException) { Diagnostic.Event("local.tags", e); }
        if (result.Image == null) foreach (var name in new[] { "cover.jpg", "folder.jpg", "cover.png", "folder.png" })
        {
            token.ThrowIfCancellationRequested();
            try
            {
                var path = Path.Combine(Path.GetDirectoryName(file), name);
                if (!File.Exists(path)) continue;
                using var image = File.OpenRead(path);
                if (image.Length <= Limit) result.Cover(result.Bytes(image, (int)image.Length), 3, "Folder · " + name);
                if (result.Image != null) break;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (InvalidDataException) { }
        }
        return result;
    }
}
