using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Threading;
using UnityEngine;

namespace TCGCustomCards.Runtime
{
    /// <summary>
    /// Card animations (.tcganim, written by TCG Studio's internal/cardanim: frames already in the graphics card's format, each deflated).
    /// Each animation that is showing has one texture whose contents are replaced frame by frame, so cards sharing it move
    /// together and no canvas is rebuilt per frame. Frames are read ahead from disk and unpacked on a worker thread, one frame in
    /// memory; a slow disk holds the last frame a little longer. An animation nobody has asked for in a few seconds is
    /// closed. Which cards ask, and that far-away ones don't, is Patches/CardAnimationLayer.
    /// </summary>
    internal sealed class CardAnimations : MonoBehaviour
    {
        /// <summary>Seconds an animation stays open after the last card showing it went away (turning a binder page back).</summary>
        private const float KeepOpen = 5f;

        private static CardAnimations _inst;
        private static readonly Dictionary<string, Clip> Clips = new Dictionary<string, Clip>();
        private static readonly HashSet<string> Failed = new HashSet<string>();
        private readonly List<string> _close = new List<string>();

        /// <summary>
        /// The animation of a file, for a card showing it this frame. Null when it can't be played (reported once) or its first
        /// frame isn't here yet: show the still picture meanwhile.
        /// </summary>
        public static Clip Use(string path)
        {
            if (string.IsNullOrEmpty(path) || Failed.Contains(path)) return null;
            if (_inst == null)
            {
                var go = new GameObject("TCGCC_CardAnimations");
                DontDestroyOnLoad(go);
                _inst = go.AddComponent<CardAnimations>();
            }
            if (!Clips.TryGetValue(path, out var clip)) Clips[path] = clip = new Clip(path);
            clip.LastUsed = Time.unscaledTime;
            clip.LastFrame = Time.frameCount;
            return clip.Texture != null ? clip : null;
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            foreach (var kv in Clips)
            {
                var clip = kv.Value;
                bool wanted = Time.frameCount - clip.LastFrame <= 1; // asked for in the last LateUpdate
                if (!wanted && now - clip.LastUsed > KeepOpen) { _close.Add(kv.Key); continue; }
                if (!wanted) continue; // nobody is showing it: not a frame is read
                clip.Tick();
                if (clip.Error == null) continue;
                Plugin.Log.LogWarning($"Card animation {Path.GetFileName(kv.Key)} can't be played ({clip.Error}): the still picture is shown");
                Failed.Add(kv.Key);
                _close.Add(kv.Key);
            }
            foreach (var path in _close)
            {
                Clips[path].Close();
                Clips.Remove(path);
            }
            _close.Clear();
        }

        /// <summary>One open animation.</summary>
        internal sealed class Clip
        {
            private const int HeaderSize = 64, Bc1 = 1, Bc3 = 3;
            private const int Idle = 0, Reading = 1, Ready = 2;

            private readonly string _path;
            private readonly object _lock = new object();
            private FileStream _file;   // the worker's, under _lock
            private bool _closed;       // under _lock
            private volatile int _state = Idle;
            private volatile string _error;
            private int _w, _h, _format, _mips, _frames;
            private float _fps;
            private byte[] _buffer;     // a frame, unpacked
            private byte[] _packed;     // the same as it is in the file
            private long[] _starts;     // where each frame starts in the file; one more = where the last ends
            private long _next;         // the frame asked for, counted on through the loops
            private float _started;
            private readonly Dictionary<Sprite, Sprite> _sprites = new Dictionary<Sprite, Sprite>();

            public float LastUsed;
            public int LastFrame;
            /// <summary>The moving picture; null until the first frame is in it.</summary>
            public Texture2D Texture { get; private set; }
            public string Error => _error;

            public Clip(string path) => _path = path;

            /// <summary>Main thread, once per game frame: puts the frame read ahead into the texture when it is due.</summary>
            public void Tick()
            {
                if (_error != null || _state == Reading) return;
                if (_state == Idle) { Read(); return; }
                long due = Texture == null ? 0 : (long)((Time.time - _started) * _fps);
                if (due < _next) return;
                if (!Upload()) return;
                _next = Math.Max(_next + 1, due); // behind (slow disk, a hitch): skip to the frame that is due
                Read();
            }

            private bool Upload()
            {
                try
                {
                    if (Texture == null)
                    {
                        Texture = new Texture2D(_w, _h, _format == Bc3 ? TextureFormat.DXT5 : TextureFormat.DXT1, _mips, false)
                        {
                            name = Path.GetFileNameWithoutExtension(_path) + "_anim",
                            wrapMode = TextureWrapMode.Clamp,
                            filterMode = FilterMode.Trilinear,
                            anisoLevel = 4,
                            hideFlags = HideFlags.DontUnloadUnusedAsset
                        };
                        _started = Time.time;
                    }
                    Texture.LoadRawTextureData(_buffer);
                    Texture.Apply(false, false);
                    return true;
                }
                catch (Exception e)
                {
                    _error = e.Message;
                    return false;
                }
            }

            private void Read()
            {
                _state = Reading;
                ThreadPool.QueueUserWorkItem(_ => ReadNext());
            }

            private void ReadNext()
            {
                lock (_lock)
                {
                    if (_closed) return;
                    try
                    {
                        if (_file == null) Open();
                        int frame = (int)(_next % _frames), size = (int)(_starts[frame + 1] - _starts[frame]);
                        _file.Seek(_starts[frame], SeekOrigin.Begin);
                        Fill(_file, _packed, size);
                        using (var unpack = new DeflateStream(new MemoryStream(_packed, 0, size), CompressionMode.Decompress))
                            Fill(unpack, _buffer, _buffer.Length);
                        _state = Ready;
                    }
                    catch (Exception e)
                    {
                        _error = e.Message;
                    }
                }
            }

            private void Open()
            {
                _file = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                var head = new byte[HeaderSize];
                Fill(_file, head, HeaderSize);
                if (head[0] != 'T' || head[1] != 'C' || head[2] != 'G' || head[3] != 'A') throw new Exception("not a card animation");
                int version = BitConverter.ToInt32(head, 4);
                if (version != 2) throw new Exception($"made for another version of the mod (format {version})");
                _w = BitConverter.ToInt32(head, 8);
                _h = BitConverter.ToInt32(head, 12);
                _format = BitConverter.ToInt32(head, 16);
                _mips = BitConverter.ToInt32(head, 20);
                _frames = BitConverter.ToInt32(head, 24);
                int size = BitConverter.ToInt32(head, 28);
                _fps = BitConverter.ToSingle(head, 32);
                if (_w < 4 || _h < 4 || _w > 4096 || _h > 4096 || _w % 4 != 0 || _h % 4 != 0 || (_format != Bc1 && _format != Bc3) ||
                    _mips < 1 || _mips > 13 || _frames < 1 || !(_fps > 0f && _fps <= 60f) || size != FrameSize())
                    throw new Exception("damaged header");
                ReadStarts();
                _buffer = new byte[size];
            }

            /// <summary>The frames' lengths stand at the end of the file and must account for all of it.</summary>
            private void ReadStarts()
            {
                long table = _file.Length - 4L * _frames;
                if (table < HeaderSize) throw new Exception("the file is cut short");
                var lengths = new byte[4 * _frames];
                _file.Seek(table, SeekOrigin.Begin);
                Fill(_file, lengths, lengths.Length);
                _starts = new long[_frames + 1];
                _starts[0] = HeaderSize;
                int longest = 0;
                for (int i = 0; i < _frames; i++)
                {
                    int n = BitConverter.ToInt32(lengths, i * 4);
                    if (n <= 0 || n > table - _starts[i]) throw new Exception("the file is damaged or cut short");
                    _starts[i + 1] = _starts[i] + n;
                    longest = Math.Max(longest, n);
                }
                if (_starts[_frames] != table) throw new Exception("the file is damaged or cut short");
                _packed = new byte[longest];
            }

            private int FrameSize()
            {
                int n = 0, block = _format == Bc3 ? 16 : 8;
                for (int i = 0; i < _mips; i++) n += (Math.Max(1, _w >> i) + 3) / 4 * ((Math.Max(1, _h >> i) + 3) / 4) * block;
                return n;
            }

            private static void Fill(Stream from, byte[] into, int count)
            {
                for (int at = 0; at < count;)
                {
                    int n = from.Read(into, at, count - at);
                    if (n <= 0) throw new EndOfStreamException("the file is cut short");
                    at += n;
                }
            }

            /// <summary>
            /// The moving picture shown the way a still one is: the same part of it (the still may be trimmed of its printed
            /// border or cropped to the card's shape).
            /// </summary>
            public Sprite Like(Sprite still)
            {
                if (_sprites.TryGetValue(still, out var s) && s != null) return s;
                var r = still.rect;
                float sx = Texture.width / (float)still.texture.width, sy = Texture.height / (float)still.texture.height;
                float x = Mathf.Clamp(r.x * sx, 0f, Texture.width - 1f), y = Mathf.Clamp(r.y * sy, 0f, Texture.height - 1f);
                var rect = new Rect(x, y, Mathf.Min(r.width * sx, Texture.width - x), Mathf.Min(r.height * sy, Texture.height - y));
                s = Sprite.Create(Texture, rect, new Vector2(0.5f, 0.5f), still.pixelsPerUnit * sx, 0, SpriteMeshType.FullRect);
                s.name = still.name + "_anim";
                s.hideFlags = HideFlags.DontUnloadUnusedAsset;
                return _sprites[still] = s;
            }

            public void Close()
            {
                foreach (var s in _sprites.Values) if (s != null) Destroy(s);
                _sprites.Clear();
                if (Texture != null) Destroy(Texture);
                Texture = null;
                // On a worker: a read may be holding the lock.
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    lock (_lock)
                    {
                        _closed = true;
                        _file?.Dispose();
                        _file = null;
                    }
                });
            }
        }
    }
}
