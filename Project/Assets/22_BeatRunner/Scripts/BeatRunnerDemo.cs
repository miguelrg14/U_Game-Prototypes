// Miguel Rodríguez Gallego
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using Prototypes.Shared;

namespace Prototypes.BeatRunner
{
    /// <summary>
    ///     A runner whose course is built from the music: beats, kicks and snares found in the song's samples. Plays
    ///     built-in synthesised tracks, or any WAV, OGG or MP3 put in the Songs folder
    /// </summary>
    [DemoScene("RB_BeatRunner")]
    public class BeatRunnerDemo : MonoBehaviour
    {
        const float Look = 2.2f, Depth = 2.4f, HorizonY = 3.0f, BottomY = -3.2f, PlayerY = -2.2f, LaneWidth = 2.1f;

        enum Phase { Choose, Loading, Playing, Results }

        sealed class Song
        {
            public string Name, Path;
            public float Bpm;
            public int Seed;
        }

        readonly List<Song> songs = new List<Song>();
        Song current;
        Phase phase = Phase.Choose;
        Chart chart;
        Analysis analysis;
        Runner runner;
        readonly Bot bot = new Bot();
        AudioSource source;
        float songTime, shownLane = 1f, latencyMs, resultsTimer;
        bool autopilot;
        string status = "";
        Task<(Analysis, Chart)> working;
        readonly List<Judgement> judged = new List<Judgement>();
        readonly List<(string text, Color color, float age, float lane)> popups = new List<(string, Color, float, float)>();
        readonly float[] spectrum = new float[64];
        readonly float[] bars = new float[32];
        float beatPulse;
        int lastBeat = -1;

        ShapeBatch shapes;
        Camera2D camera2D;

        string SongsFolder => System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Songs"));

        void Awake()
        {
            shapes = new ShapeBatch();
            var cam = Camera.main;
            if (cam != null)
            {
                if (!cam.TryGetComponent(out camera2D)) camera2D = cam.gameObject.AddComponent<Camera2D>();
                cam.backgroundColor = new Color32(14, 10, 30, 255);
                camera2D.AllowPan = false;
                camera2D.View = new Rect(-4.6f, -3.6f, 9.2f, 7.6f);
            }
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            autopilot = Array.IndexOf(Environment.GetCommandLineArgs(), "-rbBot") >= 0;
            Scan();
            Pick(songs[1]);
        }

        void OnDestroy() => shapes?.Dispose();

        void Scan()
        {
            songs.Clear();
            songs.Add(new Song { Name = "Neon Steps (built in, 104 bpm)", Bpm = 104f, Seed = 11 });
            songs.Add(new Song { Name = "Night Circuit (built in, 124 bpm)", Bpm = 124f, Seed = 23 });
            songs.Add(new Song { Name = "Overdrive (built in, 142 bpm)", Bpm = 142f, Seed = 37 });
            foreach (var folder in new[] { SongsFolder, System.IO.Path.Combine(Application.persistentDataPath, "Songs") })
            {
                if (!Directory.Exists(folder)) continue;
                foreach (var file in Directory.GetFiles(folder).OrderBy(f => f))
                {
                    string ext = System.IO.Path.GetExtension(file).ToLowerInvariant();
                    if (ext == ".wav" || ext == ".ogg" || ext == ".mp3") songs.Add(new Song { Name = System.IO.Path.GetFileNameWithoutExtension(file), Path = file });
                }
            }
        }

        void Pick(Song s)
        {
            current = s;
            source.Stop();
            phase = Phase.Loading;
            chart = null;
            popups.Clear();
            if (s.Path == null)
            {
                status = "Synthesising the track…";
                var samples = Synth.Track(s.Bpm, 48, s.Seed);
                var clip = AudioClip.Create(s.Name, samples.Length, 1, Analysis.Rate, false);
                clip.SetData(samples, 0);
                source.clip = clip;
                Analyse(samples, Analysis.Rate);
            }
            else StartCoroutine(Load(s));
        }

        IEnumerator Load(Song s)
        {
            status = $"Loading {s.Name}…";
            string ext = System.IO.Path.GetExtension(s.Path).ToLowerInvariant();
            var type = ext == ".wav" ? AudioType.WAV : ext == ".ogg" ? AudioType.OGGVORBIS : AudioType.MPEG;
            using var req = UnityWebRequestMultimedia.GetAudioClip(new Uri(s.Path).AbsoluteUri, type);
            ((DownloadHandlerAudioClip)req.downloadHandler).streamAudio = false;
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success)
            {
                status = $"Could not open {s.Name}: {req.error}";
                phase = Phase.Choose;
                yield break;
            }
            var clip = DownloadHandlerAudioClip.GetContent(req);
            clip.LoadAudioData();
            while (clip.loadState == AudioDataLoadState.Loading) yield return null;
            var raw = new float[clip.samples * clip.channels];
            if (!clip.GetData(raw, 0))
            {
                status = $"{s.Name} could not be decoded";
                phase = Phase.Choose;
                yield break;
            }
            // Mix the channels down to one for the analysis
            var mono = new float[clip.samples];
            for (int i = 0; i < mono.Length; i++)
            {
                float sum = 0f;
                for (int ch = 0; ch < clip.channels; ch++) sum += raw[i * clip.channels + ch];
                mono[i] = sum / clip.channels;
            }
            source.clip = clip;
            Analyse(mono, clip.frequency);
        }

        void Analyse(float[] mono, int rate)
        {
            status = "Listening for beats…";
            int seed = current.Seed + current.Name.Length;
            working = Threads.Run(() =>
            {
                var a = Analysis.Run(mono, rate);
                return (a, Chart.Build(a, seed));
            });
        }

        void Begin()
        {
            runner = new Runner();
            judged.Clear();
            popups.Clear();
            songTime = -1.0f; // a second of count-in before the music
            lastBeat = -1;
            phase = Phase.Playing;
            source.Stop();
            source.time = 0f;
            source.PlayScheduled(AudioSettings.dspTime + 1.0);
        }

        // ───────────────────────────── Update ─────────────────────────────

        void Update()
        {
            float dt = Time.deltaTime;
            if (LabInput.KeyDown(Key.P)) autopilot = !autopilot;
            if (LabInput.KeyDown(Key.Enter) && chart != null) Begin();

            if (working != null && working.IsCompleted)
            {
                if (working.IsFaulted) status = "The analysis failed";
                else
                {
                    (analysis, chart) = working.Result;
                    status = $"{analysis.Bpm:0.0} bpm · {chart.Notes.Count} notes";
                    Begin();
                }
                working = null;
            }

            for (int i = popups.Count - 1; i >= 0; i--)
            {
                var p = popups[i];
                p.age += dt;
                if (p.age > 0.8f) popups.RemoveAt(i);
                else popups[i] = p;
            }
            beatPulse = Mathf.Max(0f, beatPulse - dt * 3f);

            if (source.isPlaying || phase == Phase.Playing)
            {
                source.GetSpectrumData(spectrum, 0, FFTWindow.BlackmanHarris);
                for (int i = 0; i < bars.Length; i++)
                {
                    float v = Mathf.Sqrt(spectrum[i * spectrum.Length / bars.Length / 2 + 1]) * 9f;
                    bars[i] = Mathf.Max(v, bars[i] - dt * 2f);
                }
            }

            if (phase == Phase.Playing) Play(dt);
            if (phase == Phase.Results)
            {
                resultsTimer += dt;
                if (autopilot && resultsTimer > 4f) Pick(songs[(songs.IndexOf(current) + 1) % songs.Count]);
            }
        }

        void Play(float dt)
        {
            // Our own clock, pulled towards the audio's when it is running so the two never drift apart
            songTime += dt;
            if (source.isPlaying)
            {
                float audio = source.time;
                if (Mathf.Abs(audio - songTime) > 0.05f) songTime = audio;
                else songTime = Mathf.Lerp(songTime, audio, 0.1f);
            }
            float t = songTime - latencyMs / 1000f;

            if (autopilot) bot.Act(runner, chart, t);
            else
            {
                if (LabInput.KeyDown(Key.A) || LabInput.KeyDown(Key.LeftArrow)) runner.Move(-1);
                if (LabInput.KeyDown(Key.D) || LabInput.KeyDown(Key.RightArrow)) runner.Move(1);
                if (LabInput.KeyDown(Key.W) || LabInput.KeyDown(Key.UpArrow) || LabInput.KeyDown(Key.Space)) runner.Jump(t);
                if (LabInput.KeyDown(Key.S) || LabInput.KeyDown(Key.DownArrow)) runner.Slide(t);
            }
            judged.Clear();
            runner.Advance(chart, t, judged);
            foreach (var j in judged)
            {
                if (j.Note.Kind == NoteKind.Orb) popups.Add(($"+{100 * runner.Multiplier}", new Color(0.5f, 1f, 0.9f), 0f, j.Note.Lane));
                else popups.Add((j.Text, j.Good ? new Color(1f, 0.9f, 0.4f) : new Color(1f, 0.35f, 0.3f), 0f, j.Note.Lane));
            }
            int beat = Mathf.FloorToInt((t - analysis.Offset) / analysis.BeatLength);
            if (beat != lastBeat && t > analysis.Offset)
            {
                lastBeat = beat;
                beatPulse = 1f;
            }
            shownLane = Mathf.MoveTowards(shownLane, runner.Lane, dt * 14f);
            if (t > chart.Duration + 0.5f || runner.Health <= 0 && !autopilot)
            {
                source.Stop();
                phase = Phase.Results;
                resultsTimer = 0f;
            }
        }

        // ───────────────────────────── Drawing ─────────────────────────────

        /// <summary> Seconds ahead to a perspective scale: 1 at the runner, shrinking towards the horizon </summary>
        static float Scale(float ahead) => 1f / (1f + Mathf.Max(-0.2f, ahead) * Depth);

        static Vector2 Project(float lane, float ahead, float height = 0f)
        {
            float s = Scale(ahead);
            float ground = HorizonY + (PlayerY - HorizonY) * s;
            return new Vector2((lane - 1f) * LaneWidth * s, ground + height * s);
        }

        readonly List<Vector3> poly = new List<Vector3>(4);

        void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
        {
            poly.Clear();
            poly.Add(a);
            poly.Add(b);
            poly.Add(c);
            poly.Add(d);
            shapes.ConvexPolygon(poly, color);
        }

        void LateUpdate()
        {
            shapes.Clear();
            float t = songTime - latencyMs / 1000f;
            // Sky
            for (int i = 0; i < 14; i++)
                shapes.FillRect(new Rect(-12f, HorizonY + i * 0.35f, 24f, 0.36f), Color.Lerp(new Color(0.45f, 0.12f, 0.4f), new Color(0.06f, 0.04f, 0.16f), i / 13f));
            shapes.Disc(new Vector2(2.6f, HorizonY + 0.55f), 0.8f + beatPulse * 0.06f, new Color(1f, 0.55f, 0.35f));
            for (int k = 0; k < 4; k++) shapes.FillRect(new Rect(1.7f, HorizonY + 0.12f + k * 0.22f, 1.8f, 0.05f + k * 0.012f), new Color(0.45f, 0.12f, 0.4f));
            // The music's spectrum as a skyline on the horizon
            for (int i = 0; i < bars.Length; i++)
            {
                float h = 0.1f + Mathf.Min(1.2f, bars[i] * 1.2f);
                float x = -6f + i * 0.375f;
                shapes.FillRect(new Rect(x, HorizonY, 0.3f, h), new Color(0.25f, 0.1f, 0.45f));
                shapes.FillRect(new Rect(x, HorizonY + h - 0.06f, 0.3f, 0.06f), new Color(0.9f, 0.4f, 0.9f, 0.8f));
            }
            // Ground and road
            shapes.FillRect(new Rect(-12f, -8f, 24f, 8f + HorizonY), new Color(0.07f, 0.05f, 0.14f));
            var nearL = Project(-0.5f, -0.25f);
            var nearR = Project(2.5f, -0.25f);
            var farL = Project(-0.5f, Look + 2f);
            var farR = Project(2.5f, Look + 2f);
            Quad(nearL, farL, farR, nearR, new Color(0.13f, 0.1f, 0.22f));
            for (int l = 0; l <= Chart.Lanes; l++)
            {
                var a = Project(l - 0.5f, -0.25f);
                var b = Project(l - 0.5f, Look + 2f);
                shapes.ThickLine(a, b, l == 0 || l == Chart.Lanes ? 0.06f : 0.025f, l == 0 || l == Chart.Lanes ? new Color(0.9f, 0.3f, 0.9f) : new Color(0.5f, 0.4f, 0.8f, 0.5f));
            }
            if (analysis != null)
            {
                // Beat lines slide towards the runner; each bar's first beat is brighter
                float beatLen = analysis.BeatLength;
                int first = Mathf.CeilToInt((t - 0.25f - analysis.Offset) / beatLen);
                for (int k = first; analysis.Offset + k * beatLen < t + Look + 1f; k++)
                {
                    float ahead = analysis.Offset + k * beatLen - t;
                    var a = Project(-0.5f, ahead);
                    var b = Project(2.5f, ahead);
                    bool down = ((k % 4) + 4) % 4 == 0;
                    shapes.ThickLine(a, b, (down ? 0.07f : 0.03f) * Scale(ahead), new Color(0.6f, 0.5f, 1f, down ? 0.7f : 0.3f));
                }
            }
            if (chart != null && phase == Phase.Playing)
            {
                // Far notes first so near ones cover them
                for (int i = chart.Notes.Count - 1; i >= 0; i--)
                {
                    var n = chart.Notes[i];
                    float ahead = n.Time - t;
                    if (ahead < -0.12f || ahead > Look + 1f) continue;
                    Draw(n, ahead);
                }
            }
            if (runner != null) Player(t);
            shapes.Render();
        }

        void Draw(Note n, float ahead)
        {
            float s = Scale(ahead);
            float fade = Mathf.Clamp01((Look + 1f - ahead) / 0.8f);
            switch (n.Kind)
            {
                case NoteKind.Orb:
                {
                    var c = Project(n.Lane, ahead, 0.45f);
                    shapes.Disc(c, 0.36f * s, new Color(0.3f, 1f, 0.85f, 0.25f * fade));
                    shapes.Disc(c, 0.22f * s, new Color(0.4f, 1f, 0.9f, fade));
                    shapes.Disc(c + new Vector2(-0.06f, 0.06f) * s, 0.08f * s, new Color(1f, 1f, 1f, fade));
                    break;
                }
                case NoteKind.Hurdle:
                {
                    var l = Project(n.Lane - 0.42f, ahead);
                    var r = Project(n.Lane + 0.42f, ahead);
                    var col = new Color(1f, 0.45f, 0.25f, fade);
                    Quad(l, l + new Vector2(0f, 0.55f * s), r + new Vector2(0f, 0.55f * s), r, new Color(0.5f, 0.15f, 0.12f, fade));
                    shapes.ThickLine(l + new Vector2(0f, 0.55f * s), r + new Vector2(0f, 0.55f * s), 0.1f * s, col);
                    for (int k = 0; k < 4; k++)
                    {
                        float x0 = Mathf.Lerp(l.x, r.x, k / 4f + 0.05f), x1 = Mathf.Lerp(l.x, r.x, k / 4f + 0.17f);
                        Quad(new Vector2(x0, l.y + 0.08f * s), new Vector2(x1, l.y + 0.45f * s), new Vector2(x1 + 0.08f * s, l.y + 0.45f * s), new Vector2(x0 + 0.08f * s, l.y + 0.08f * s), col);
                    }
                    break;
                }
                default:
                {
                    var l = Project(n.Lane - 0.45f, ahead);
                    var r = Project(n.Lane + 0.45f, ahead);
                    var col = new Color(0.4f, 0.6f, 1f, fade);
                    float h = 1.05f * s;
                    shapes.ThickLine(l, l + new Vector2(0f, h + 0.2f * s), 0.08f * s, col * 0.8f);
                    shapes.ThickLine(r, r + new Vector2(0f, h + 0.2f * s), 0.08f * s, col * 0.8f);
                    Quad(l + new Vector2(0f, h), l + new Vector2(0f, h + 0.3f * s), r + new Vector2(0f, h + 0.3f * s), r + new Vector2(0f, h), col);
                    break;
                }
            }
        }

        void Player(float t)
        {
            float jump = t - runner.JumpAt, slide = t - runner.SlideAt;
            float up = jump >= 0f && jump < Runner.Air ? Mathf.Sin(jump / Runner.Air * Mathf.PI) * 1.1f : 0f;
            bool low = slide >= 0f && slide < Runner.Duck;
            var feet = Project(shownLane, 0f, up);
            var body = new Color(1f, 0.85f, 0.95f);
            var glow = new Color(1f, 0.4f, 0.85f);
            // Shadow stays on the ground while jumping
            var ground = Project(shownLane, 0f);
            shapes.Disc(ground, 0.32f - up * 0.1f, new Color(0, 0, 0, 0.4f));
            if (low)
            {
                shapes.ThickLine(feet + new Vector2(-0.45f, 0.15f), feet + new Vector2(0.3f, 0.25f), 0.3f, glow);
                shapes.Disc(feet + new Vector2(0.42f, 0.3f), 0.17f, body);
                return;
            }
            float run = Mathf.Sin(Time.time * 16f) * (up > 0f ? 0f : 1f);
            var hip = feet + new Vector2(0f, 0.6f);
            var neck = feet + new Vector2(0f, 1.15f);
            shapes.ThickLine(hip, feet + new Vector2(0.2f * run, up > 0f ? 0.2f : 0f), 0.13f, glow * 0.8f);
            shapes.ThickLine(hip, feet + new Vector2(-0.2f * run, up > 0f ? 0.3f : 0f), 0.13f, glow * 0.8f);
            shapes.ThickLine(hip, neck, 0.28f, glow);
            shapes.ThickLine(neck, neck + new Vector2(-0.3f * run, -0.35f), 0.1f, body);
            shapes.ThickLine(neck, neck + new Vector2(0.3f * run, -0.35f), 0.1f, body);
            shapes.Disc(neck + new Vector2(0f, 0.22f), 0.17f, body);
        }

        // ───────────────────────────── GUI ─────────────────────────────

        void OnGUI()
        {
            if (camera2D == null) return;
            var cam = camera2D.Camera;
            float sc = PanelGUI.Scale;
            var big = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = Mathf.RoundToInt(24 * sc), alignment = TextAnchor.MiddleCenter };
            big.normal.textColor = Color.white;
            foreach (var (text, color, age, lane) in popups)
            {
                var w = Project(lane, 0f, 1.6f + age * 1.2f);
                var sp = cam.WorldToScreenPoint(w);
                big.normal.textColor = new Color(color.r, color.g, color.b, 1f - age / 0.8f);
                GUI.Label(new Rect(sp.x - 100f, Screen.height - sp.y - 20f, 200f, 40f), text, big);
            }
            float centre = (Screen.width - PanelGUI.ScreenWidth + PanelGUI.LeftInset) / 2f;
            big.normal.textColor = Color.white;
            if (runner != null && phase != Phase.Choose)
            {
                GUI.Label(new Rect(centre - 300f, 10f * sc, 600f, 34f * sc), $"{runner.Score:N0}", big);
                var small = new GUIStyle(big) { fontSize = Mathf.RoundToInt(17 * sc) };
                string mult = runner.Multiplier > 1 ? $"  ·  ×{runner.Multiplier}" : "";
                GUI.Label(new Rect(centre - 300f, 42f * sc, 600f, 26f * sc), $"combo {runner.Combo}{mult}  ·  hearts {runner.Health}", small);
                if (chart != null)
                {
                    float progress = Mathf.Clamp01(songTime / chart.Duration);
                    GUI.color = new Color(1f, 1f, 1f, 0.15f);
                    GUI.DrawTexture(new Rect(centre - 200f * sc, 74f * sc, 400f * sc, 4f * sc), Texture2D.whiteTexture);
                    GUI.color = new Color(1f, 0.5f, 0.9f);
                    GUI.DrawTexture(new Rect(centre - 200f * sc, 74f * sc, 400f * sc * progress, 4f * sc), Texture2D.whiteTexture);
                    GUI.color = Color.white;
                }
                if (songTime < 0f && phase == Phase.Playing) GUI.Label(new Rect(centre - 300f, Screen.height * 0.4f, 600f, 40f * sc), "Ready…", big);
            }
            if (phase == Phase.Results && runner != null)
            {
                var res = new GUIStyle(big) { fontSize = Mathf.RoundToInt(30 * sc) };
                float pct = runner.OrbsSeen > 0 ? 100f * runner.Orbs / runner.OrbsSeen : 0f;
                string grade = runner.Health <= 0 ? "Out of hearts" : runner.Hits == 0 && pct > 95f ? "S" : pct > 85f ? "A" : pct > 70f ? "B" : "C";
                GUI.Label(new Rect(centre - 400f, Screen.height * 0.33f, 800f, 50f * sc), $"{grade}  ·  {runner.Score:N0}", res);
                GUI.Label(new Rect(centre - 400f, Screen.height * 0.33f + 50f * sc, 800f, 40f * sc), $"orbs {runner.Orbs}/{runner.OrbsSeen}  ·  hits {runner.Hits}  ·  best combo {runner.BestCombo}  ·  Enter to run again", big);
            }
            if (phase == Phase.Loading) GUI.Label(new Rect(centre - 300f, Screen.height * 0.4f, 600f, 40f * sc), status, big);

            PanelGUI.Begin();
            PanelGUI.Title("Beat Runner", "A course built from the music");
            PanelGUI.Header("Song");
            PanelGUI.Value("Playing", current?.Name ?? "–");
            if (analysis != null)
            {
                PanelGUI.Value("Tempo · first beat", $"{analysis.Bpm:0.0} bpm · {analysis.Offset:0.00} s");
                PanelGUI.Value("Onsets · notes", $"{analysis.Onsets.Count} · {chart.Notes.Count}");
                PanelGUI.Value("Hurdles · bars · orbs", $"{chart.Notes.Count(n => n.Kind == NoteKind.Hurdle)} · {chart.Notes.Count(n => n.Kind == NoteKind.Bar)} · {chart.Notes.Count(n => n.Kind == NoteKind.Orb)}");
            }
            foreach (var s in songs)
                if (PanelGUI.Button(s == current ? $"• {s.Name}" : s.Name)) Pick(s);
#if UNITY_WEBGL && !UNITY_EDITOR
            PanelGUI.Muted("The desktop version also plays your own WAV, OGG and MP3 files.");
#else
            PanelGUI.Muted($"Put WAV, OGG or MP3 files in {SongsFolder} and rescan: each is analysed when chosen.");
            if (PanelGUI.Button("Rescan the Songs folder")) Scan();
            if (PanelGUI.Button("Open the Songs folder"))
            {
                Directory.CreateDirectory(SongsFolder);
                Application.OpenURL(new Uri(SongsFolder).AbsoluteUri);
            }
#endif
            PanelGUI.Header("Play");
            PanelGUI.Muted("A / D change lane, W or Space jumps the red hurdles, S slides under the blue bars, orbs are collected by being in their lane.");
            autopilot = PanelGUI.Toggle("Autopilot (P)", autopilot);
            latencyMs = PanelGUI.Slider("Audio latency (ms)", latencyMs, -150f, 150f, "0");
            if (chart != null && PanelGUI.Button("Run again (Enter)")) Begin();
            PanelGUI.Muted("Spectral flux finds where sounds start; low-band hits near the beat grid become hurdles, high-band ones bars, and the rest orbs whose lane follows how bright they sound.");
            PanelGUI.End();
        }
    }
}
