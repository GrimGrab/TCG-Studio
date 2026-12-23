using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace TCGCustomCards.Runtime.HitMoments
{
    internal sealed partial class MomentInfo
    {
        private static List<MomentInfo> Read()
        {
            using (var s = typeof(MomentInfo).Assembly.GetManifestResourceStream("TCGCustomCards.moment.moments.json"))
            using (var r = new StreamReader(s))
                return JsonConvert.DeserializeObject<List<Entry>>(r.ReadToEnd()).Select(e => new MomentInfo(e.id, e.kind, e.hit, e.main, e.light, e.beats, e.quiet, e.still)).ToList();
        }

#pragma warning disable 0649 // filled in from the file
        private sealed class Entry
        {
            public string id, main, light;
            public MomentKind kind;
            public float hit, quiet;
            public float[] beats;
            public bool still;
        }
#pragma warning restore 0649
    }
}
