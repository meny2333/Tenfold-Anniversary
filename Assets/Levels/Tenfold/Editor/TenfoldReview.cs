using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using DancingLineFanmade.Level;
using DancingLineFanmade.UI;
using System.IO;
using System.Reflection;
using System.Linq;
using System.Collections.Generic;
namespace Tenfold
{
[InitializeOnLoad]
public static class TenfoldReview
{
    const string Key = "Tenfold.Review";
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly MethodInfo Turn = typeof(Player).GetMethod("Turn", Hidden);
    static string Dir => System.Environment.GetEnvironmentVariable("TENFOLD");
    static int frame = -1, turn, second = -1, index, errors, lastTurnFrame = -10;
    static float end = -1, dead = -1;
    static bool revived;
    static TenfoldStage stage;
    static Texture2D pixels;
    static RenderTexture target;
    static System.Diagnostics.Process encoder;
    static Stream pipe;
    static byte[] rawBuf;
    static bool IsHd60 => Feature("-hd60");
    static bool Feature(string name) => System.Environment.GetCommandLineArgs().Contains(name);
    static TenfoldReview()
    {
        if (SessionState.GetBool(Key, false))
            Attach();
    }
    static void Attach()
    {
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        Application.logMessageReceived += OnMessage;
    }
    static void OnMessage(string msg, string trace, LogType kind)
    {
        if (kind == LogType.Error || kind == LogType.Exception || kind == LogType.Assert)
        {
            errors++;
            Log(msg + trace);
        }
    }
    static void Log(string msg) => File.AppendAllText(Dir + "/route.txt", msg + "\n");
    public static void Run()
    {
        ShaderUtil.allowAsyncCompilation = false;
        if (Feature("-rebuild"))
            TenfoldBuilder.Build();
        EditorSceneManager.OpenScene(TenfoldBuilder.Scene);
        SessionState.SetBool(Key, true);
        Attach();
        EditorApplication.EnterPlaymode();
    }
    static void Quit(int code)
    {
        SessionState.EraseBool(Key);
        EditorApplication.update -= Tick;
        if (pipe != null)
        {
            try { pipe.Flush(); pipe.Close(); } catch { }
            pipe = null;
        }
        if (encoder != null)
        {
            try
            {
                encoder.WaitForExit(120000);
                Log($"encoder exit={encoder.ExitCode}");
                encoder.Dispose();
            }
            catch (System.Exception e) { Log("encoder close err: " + e.Message); }
            encoder = null;
        }
        Log($"exit={code} errors={errors} frames={index}");
        EditorApplication.Exit(code);
    }
    static void Grab(Camera cam, string name)
    {
        int w = IsHd60 ? 1920 : 900;
        int h = IsHd60 ? 1080 : 506;
        if (!target)
        {
            target = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            pixels = new Texture2D(w, h, TextureFormat.RGB24, false);
        }
        var old = RenderTexture.active;
        var prev = cam.targetTexture;
        try
        {
            cam.targetTexture = target;
            cam.Render();
            if (Feature("-movie"))
            {
                var p = stage.subject.position;
                var screen = cam.WorldToScreenPoint(p);
                File.AppendAllText(
                    Dir + "/frames.tsv",
                    System.FormattableString.Invariant(
                        $"{name}\t{(p.x + p.z) / TenfoldStage.Speed:F5}\t{screen.x:F2}\t{target.height - screen.y:F2}\t{turn}\n"));
            }
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            if (IsHd60)
            {
                if (encoder == null)
                {
                    string mp4 = Dir + "/Decade_1080p60.mp4";
                    string audio = Path.GetFullPath("Assets/Levels/Tenfold/Decade.ogg");
                    var psi = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "ffmpeg",
                        Arguments = $"-y -loglevel warning -f rawvideo -pix_fmt rgb24 -s {w}x{h} -r 60 -i - -i \"{audio}\" -vf vflip -c:v libx264 -preset fast -crf 17 -pix_fmt yuv420p -movflags +faststart -c:a aac -b:a 192k -shortest \"{mp4}\"",
                        UseShellExecute = false,
                        RedirectStandardInput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true,
                    };
                    encoder = System.Diagnostics.Process.Start(psi);
                    encoder.ErrorDataReceived += (_, e) => { if (!string.IsNullOrEmpty(e.Data)) Log("[ffmpeg] " + e.Data); };
                    encoder.BeginErrorReadLine();
                    pipe = encoder.StandardInput.BaseStream;
                }
                var raw = pixels.GetRawTextureData<byte>();
                if (rawBuf == null || rawBuf.Length != raw.Length)
                    rawBuf = new byte[raw.Length];
                raw.CopyTo(rawBuf);
                pipe.Write(rawBuf, 0, rawBuf.Length);
                // Save select native 1080p PNG hero frames for crisp poster & review!
                if (index == 360 || index == 3240 || index == 9240 || index == 10560 || index == 10860)
                {
                    pixels.Apply();
                    File.WriteAllBytes(Dir + "/hero_" + index.ToString("00000") + ".png", pixels.EncodeToPNG());
                }
            }
            else
            {
                pixels.Apply();
                File.WriteAllBytes(Dir + "/" + name + ".jpg", pixels.EncodeToJPG(89));
            }
        }
        finally
        {
            cam.targetTexture = prev;
            RenderTexture.active = old;
        }
    }
    static int Stat(Player p, string key) => (int)typeof(Player).GetProperty(key, Hidden).GetValue(p);
    static MeshCollider[] contacts;
    static int samples, gaps,flights;
    static float peak,launch;
    static bool crossed;
    static readonly (float from,float until,float middle)[] jumps={ (46.25f,48.125f,47.03f),(63.4375f,65,64.14f),(90,92.5f,91.09f) };
    static MeshCollider[] decks;
    static void CheckDeck(Vector3 pos, float t)
    {
        if (t>=180 || t<0 || Feature("-miss") || Feature("-edgeMiss")) return;
        samples++;
        var ray=new Ray(pos+Vector3.up*.02f,Vector3.down);
        decks ??= stage.GetComponentsInChildren<MeshCollider>();
        bool grounded=false;
        foreach(var k in decks)
            if (k.Raycast(ray,out var hit,.58f) && hit.distance>.46f) { grounded=true; break; }
        if(flights<jumps.Length && t>=jumps[flights].from && t<jumps[flights].until)
        {
            var j=jumps[flights];
            if(!grounded && pos.y>0)
            {
                if(peak==0) launch=t;
                peak=Mathf.Max(peak,pos.y);
                if(Mathf.Abs(t-j.middle)<.09f && pos.y>.8f && !decks.Any(k=>k.Raycast(ray,out _,pos.y+.6f))) crossed=true;
                return;
            }
            if(grounded && peak>0)
            {
                Log($"Flight {flights+1} launch={launch:F3} peak={peak:F3} clear={crossed} land={t:F3} spare={j.until-t:F3}");
                if(!crossed || j.until-t<.20f) gaps++;
                flights++; peak=0; crossed=false;
            }
        }
        if(grounded) return;
        if (++gaps<=6) Log($"Missing surface at {t:F5} {pos:F3}");
    }
    static void KeySample(Vector3 pos, float t)
    {
        if (t < 48.5f || t > 60.5f || !Feature("-movie")) return;
        var file = Dir + "/keys.tsv";
        if (contacts == null)
        {
            contacts = stage.keys.Select(k => k.GetComponent<MeshCollider>()).ToArray();
            File.WriteAllText(file, "seconds\tcontact\t" + string.Join("\t", contacts.Select(k => k.name)) + "\n");
        }
        var ray = new Ray(pos, Vector3.down);
        var hit = contacts.FirstOrDefault(k => k.Raycast(ray, out _, .63f));
        string levels = string.Join("\t", contacts.Select(k => k.transform.position.y.ToString("F4", System.Globalization.CultureInfo.InvariantCulture)));
        File.AppendAllText(file, System.FormattableString.Invariant($"{t:F5}\t{(hit ? hit.name : "-")}\t{levels}\n"));
    }
    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying || Time.frameCount == frame || !Player.Instance)
                return;
            frame = Time.frameCount;
            var p = Player.Instance;
            if (!stage)
            {
                stage = Object.FindFirstObjectByType<TenfoldStage>();
                if (!Feature("-realTime"))
                    Time.captureFramerate = 60;
                Log("Controlled Player.StartGame and Turn, captureRate=" + Time.captureFramerate);
            }
            if (frame < 65)
                return;
            var pos = p.transform.position;
            float t = (pos.x + pos.z) / TenfoldStage.Speed;
            var state = LevelManager.GameState;
            if (Time.timeSinceLevelLoad > 206)
            {
                Quit(8);
                return;
            }
            if (!p.gameStarts)
            {
                if (p.Falling || state != GameStatus.Waiting || !p.allowTurn)
                    return;
                Log($"Start {pos:F3} t={t:F4}");
                if (dead >= 0)
                {
                    if (Mathf.Abs(t - 140.3125f) > .05f || p.transform.forward.x < .99f)
                    {
                        Quit(9);
                        return;
                    }
                    revived = true;
                    turn = stage.path.Count(q => (q.x + q.z) / TenfoldStage.Speed < t);
                }
                p.gameStarts = true;
                p.StartCoroutine("StartGame", 0f);
                return;
            }
            if (state == GameStatus.Waiting)
                return;
            int gems = Stat(p, "BlockCount"), crowns = Stat(p, "CrownCount");
            if (t<9 && Feature("-movie"))
            {
                var file=Dir+"/snow.tsv";
                if (!File.Exists(file))
                {
                    Log($"Winter lift ease={(int)DG.Tweening.Ease.OutBack} duration={TenfoldStage.RiseSeconds:F7}");
                    File.WriteAllText(file,"seconds\t"+string.Join("\t", stage.lifts.Select(x=>x.ToString("F6")))+"\n");
                }
                File.AppendAllText(file,$"{t:F6}\t"+string.Join("\t", stage.banks.Select(b=>b.localPosition.y.ToString("F6")))+"\n");
            }
            KeySample(pos, t);
            CheckDeck(pos, t);
            if (second != Mathf.FloorToInt(t))
            {
                second = Mathf.FloorToInt(t);
                Log($"{state} t={t:F3} audio={AudioManager.Time:F3} pos={pos:F2} turns={turn} gems={gems} crowns={crowns} lit={stage.Lit} acts={stage.Acts}");
                if (!Feature("-movie") && !IsHd60 && !Feature("-miss"))
                    Grab(p.sceneCamera, "shot" + second.ToString("000"));
            }
            if ((Feature("-movie") && frame % 2 == 0) || IsHd60)
                Grab(p.sceneCamera, "frame" + (index++).ToString("00000"));
            if (Feature("-edgeMiss") && t>1.14f)
            {
                if (state == GameStatus.Playing && t<1.6f) return;
                var wall = Physics.OverlapSphere(pos,.56f).FirstOrDefault(h=>h.CompareTag("Obstacle"));
                Log($"First turn omitted: {state} t={t:F5} position={pos:F3} contact={wall?.name}");
                Grab(p.sceneCamera,"Impact");
                Quit(turn==0 && wall && wall.name=="Snow ledge" && state==GameStatus.Died && errors==0 ? 0 : 10);
                return;
            }
            if (state == GameStatus.Died || (state == GameStatus.Moving && !p.allowTurn))
            {
                if (!Feature("-miss") || revived || crowns != 3)
                {
                    Quit(3);
                    return;
                }
                if (dead < 0)
                {
                    dead = Time.time;
                    Log("Missed deliberately at " + t);
                }
                else if (Time.time - dead > 2 && dead < 200)
                {
                    LevelUI.Instance.RevivePlayer();
                    dead = 300;
                }
                return;
            }
            if (Feature("-miss") && !revived && t > 140.48f)
                return;
            if (state == GameStatus.Completed)
            {
                if (end < 0)
                {
                    end = Time.time;
                    Log($"Finish t={t:F3}");
                }
                if (Time.time - end < 4)
                    return;
                var ui = LevelUI.Instance;
                var text = (UnityEngine.UI.Text) typeof(LevelUI).GetField("percentage", Hidden).GetValue(ui);
                var groups = (List<CanvasGroup>)typeof(LevelUI).GetField("normalAlpha", Hidden).GetValue(ui);
                Log($"UI={text.text} active={text.isActiveAndEnabled} alpha={groups.Min(g=>g.alpha)} turns={turn} gems={gems} crowns={crowns}");
                Log($"Coda lit={stage.Lit} acts={stage.Acts} remainingBursts={stage.bursts.Count(b => b.localScale.x > 0)}");
                if (revived)
                    Grab(p.sceneCamera, "ReviveFinal");
                if (samples>0) Log($"Deck samples={samples} gaps={gaps}");
                Quit(gaps == 0 && (revived || flights==3) && turn == stage.path.Length && gems == (revived ? 2 : 10) && crowns == (revived ? 2 : 3) && stage.Lit == gems &&
                             stage.Acts == 3 && text.isActiveAndEnabled && text.text.Trim() == "100%" &&
                             groups.All(g => g.alpha > .9f) && errors == 0
                         ? 0
                         : 4);
                return;
            }
            if (turn < stage.path.Length && frame > lastTurnFrame + 2 &&
                Vector3.Dot(stage.path[turn] - pos, p.transform.forward) < Time.deltaTime * TenfoldStage.Speed * .5f &&
                (new Vector2(stage.path[turn].x - pos.x, stage.path[turn].z - pos.z)).sqrMagnitude < 6.25f)
            {
                if (p.Falling)
                {
                    Log("airborne at " + t);
                    Quit(5);
                    return;
                }
                if (Feature("-realTime"))
                    File.AppendAllText(Dir+"/sync.tsv", System.FormattableString.Invariant($"{turn+1}\t{(stage.path[turn].x+stage.path[turn].z)/TenfoldStage.Speed:F6}\t{t:F6}\t{AudioManager.Time:F6}\n"));
                Turn.Invoke(p, null);
                lastTurnFrame = frame;
                turn++;
            }
        }
        catch (System.Exception e)
        {
            Log(e.ToString());
            Quit(6);
        }
    }
}
}
