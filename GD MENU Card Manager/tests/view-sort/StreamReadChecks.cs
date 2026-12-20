#if WINDOWS
using System;
using System.IO;
using System.Reflection;
using Aaru.DiscImages;
using Aaru.Filters;
using DiscUtils;
using VrSharp.Pvr;

internal static partial class ViewSortChecks
{
    // A successful read can return fewer bytes than requested before EOF.
    private sealed class ShortReadStream : MemoryStream
    {
        public ShortReadStream(byte[] bytes) : base(bytes) { }

        public override int Read(byte[] buffer, int offset, int count) =>
            base.Read(buffer, offset, Math.Min(count, 3));

        public override int Read(Span<byte> buffer) => base.Read(buffer[..Math.Min(buffer.Length, 3)]);
    }

    private static void CheckArchiveReads()
    {
        var type = typeof(SevenZip.Formats).Assembly.GetType("SevenZip.FileChecker", throwOnError: true);
        var signature = type.GetMethod("CheckSignature", new[]
        {
            typeof(Stream), typeof(int).MakeByRefType(), typeof(bool).MakeByRefType()
        });
        var data = new byte[1536];
        data[0] = 0x7e;
        using var stream = new ShortReadStream(data);
        var args = new object[] { stream, 0, false };
        Check((SevenZip.InArchiveFormat)signature.Invoke(null, args) == SevenZip.InArchiveFormat.Tar,
            "TAR trailer missed on a short read");

        data[^1] = 1;
        try
        {
            signature.Invoke(null, args);
            throw new InvalidOperationException("Partially read trailer misidentified as TAR");
        }
        catch (TargetInvocationException error) when (error.InnerException is ArgumentException) { }
        Console.WriteLine("PASS NET10-07 archive detection checks both complete TAR trailer blocks");
    }

    private static void CheckTextureReads()
    {
        var data = new byte[20];
        "PVRT"u8.CopyTo(data.AsSpan(4));
        data[8] = 8;
        using var stream = new ShortReadStream(data) { Position = 4 };
        Check(PvrTexture.Is(stream, 16) && stream.Position == 4, "Split PVR probe moved the stream");
        stream.SetLength(18);
        Check(!PvrTexture.Is(stream, 16) && stream.Position == 4, "Truncated PVR probe");
        try
        {
            _ = new PvrTexture(stream, 16);
            throw new InvalidOperationException("Truncated PVR texture accepted");
        }
        catch (EndOfStreamException) { }
        Console.WriteLine("PASS NET10-06 split and truncated PVR reads and probe position");
    }

    private static void CheckBlockReads()
    {
        byte[] bytes = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16 };
        using var storage = new ShortReadStream(bytes);
        using var sparse = SparseStream.FromStream(storage, Ownership.None);
        var type = typeof(SparseStream).Assembly.GetType("DiscUtils.AligningStream", throwOnError: true);
        using var blocks = (Stream)Activator.CreateInstance(type, sparse, Ownership.None, 8);
        blocks.Position = 5;
        Check(blocks.ReadByte() == 6, "Split block read");
        blocks.Position = 2;
        blocks.WriteByte(20);
        Check(bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 1, 2, 20, 4, 5, 6, 7, 8 }), "Adjacent data changed");

        storage.SetLength(10);
        blocks.Position = 9;
        blocks.WriteByte(30);
        Check(bytes.AsSpan(8).SequenceEqual(new byte[] { 9, 30, 0, 0, 0, 0, 0, 0 }), "Stale block tail");
        Console.WriteLine("PASS NET10-05 split block reads, unaligned updates and end-of-stream padding");
    }

    private static void CheckDescriptorReads()
    {
        static ZZZNoFilter Probe(byte[] data)
        {
            var filter = new ZZZNoFilter();
            filter.Open(new ShortReadStream(data));
            return filter;
        }

        Check(new Gdi().Identify(Probe("1\n1 0 4 2352 track01.bin 0\n"u8.ToArray())), "Short GDI probe");
        Check(new CloneCd().Identify(Probe("[CloneCD]\r\nVersion=3\r\n"u8.ToArray())), "Short CCD probe");

        var mds = new byte[88];
        "MEDIA DESCRIPTOR"u8.CopyTo(mds);
        mds[16] = 1;
        Check(new Alcohol120().Identify(Probe(mds)), "Split MDS header");
        var cdi = new byte[24];
        cdi[4] = cdi[6] = cdi[14] = 1;
        cdi[18] = cdi[19] = 0xff;
        cdi[20] = 20;
        Check(new DiscJuggler().Identify(Probe(cdi)), "Split CDI descriptor");
        cdi[20] = 8;
        Check(!new DiscJuggler().Identify(Probe(cdi)) && !new DiscJuggler().Open(Probe(cdi)),
            "Truncated CDI descriptor accepted");
        Console.WriteLine("PASS NET10-04 short GDI and CCD files, split MDS and CDI reads, truncated CDI");
    }
}
#endif
