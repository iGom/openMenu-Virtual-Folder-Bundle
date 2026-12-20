#if WINDOWS
using System;
using System.IO;
using Aaru.DiscImages;
using Aaru.Filters;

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
