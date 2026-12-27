using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using static System.Math;
using F = System.Drawing.PointF;

sealed partial class Motion : IDisposable {
 const int N = 576;

 sealed class CharacterPack : IDisposable {
  public readonly bool IsGemini;
  public readonly bool UsesLumiCake;
  public readonly PetRig IdleRig, AirRig;
  public readonly int[][] Cells = new int[16][];
  public readonly Bitmap[] Shoes = { new(128, 124, PixelFormat.Format32bppPArgb), new(128, 124, PixelFormat.Format32bppPArgb) };

  public CharacterPack(bool isGemini, IReadOnlyDictionary<string,byte[]> files=null) {
   IsGemini = isGemini;
   UsesLumiCake = !isGemini && (files == null || files.ContainsKey("lumi-cake.enabled"));
   try {
    IdleRig = new PetRig(isGemini, false, files);
    AirRig = new PetRig(isGemini, true, files);
    LoadSheets(files);
   } catch {
    Dispose();
    throw;
   }
  }

  void LoadSheets(IReadOnlyDictionary<string,byte[]> files) {
   bool isGemini = IsGemini;
   string pfx = isGemini ? "Lumi.Assets.gemini_" : "Lumi.";
   Bitmap Sheet(string file) {
    using var stream = PetRig.Asset(files, file, pfx + file);
    return PetRig.Png(stream, 1254, 1254);
   }
   using var sheet = Sheet("daily.png");
   using var book = Sheet("book.png");
   using var cake = Sheet("cake.png");
   using var morning = Sheet("morning.png");

   ExtractBoots(sheet);

   for (int cell = 0; cell < 16; cell++) {
    using var pic = new Bitmap(N, N, PixelFormat.Format32bppPArgb);
    using (var g = Graphics.FromImage(pic)) {
     g.InterpolationMode = InterpolationMode.HighQualityBicubic;
     g.SmoothingMode = SmoothingMode.AntiAlias;
     g.ScaleTransform(N / 1254f, N / 1254f);
     if (cell == 2) {
      // Exclude static walking legs below skirt hem so articulated StepLegs renders crisp knees & boots!
      using var clip = isGemini
       ? Shape("0 924;325 942;460 956;630 936;760 1005;760 1254;0 1254;0 924")
       : Shape("0 898;249 933;324 957 366 979 441 978;486 989 572 1014 656 972;701 1002;773 1075;773 1254;0 1254;0 898");
      g.SetClip(clip, CombineMode.Exclude);
     }
     Bitmap src = cell < 4 ? sheet : cell < 8 ? book : cell < 12 ? cake : morning;
     g.DrawImage(src, new Rectangle(0, 0, 1254, 1254), new Rectangle(cell % 2 * 627, cell / 2 % 2 * 627, 627, 627), GraphicsUnit.Pixel);
    }
    var data = pic.LockBits(new(0, 0, N, N), ImageLockMode.ReadOnly, pic.PixelFormat);
    try {
     if (data.Stride != N * 4) throw new InvalidDataException("无效的动作图像布局");
     Cells[cell] = new int[N * N];
     System.Runtime.InteropServices.Marshal.Copy(data.Scan0, Cells[cell], 0, N * N);
    } finally { pic.UnlockBits(data); }
   }
  }

  void ExtractBoots(Bitmap sheet) {
   for (int i = 0; i < 2; i++) {
    using var g = Graphics.FromImage(Shoes[i]);
    g.Clear(Color.Transparent);
    if (!IsGemini) {
     int x = i == 0 ? 75 : 268;
     g.TranslateTransform(-x, -500);
     using var path = Shape(i == 0
      ? "77 558;108 532;138 514;198 551;166 613;77 586;77 558"
      : "281 538;342 502;387 546;383 610;279 610;281 538");
     g.SetClip(path);
     g.DrawImageUnscaled(sheet, 0, -627);
    } else {
     // Exact calibrated leg-warmer + violet Mary-Jane shoe cutouts from grid_gemini_walk.png!
     int x = i == 0 ? 105 : 260;
     g.TranslateTransform(-x, -496);
     using var path = Shape(i == 0
      ? "110 550;158 504;224 514;218 595;174 614;108 602;110 550"
      : "268 525;314 498;356 542;352 612;288 614;266 568;268 525");
     g.SetClip(path);
     g.DrawImageUnscaled(sheet, 0, -627);
    }
   }
  }

  public void Dispose() {
   IdleRig?.Dispose();
   AirRig?.Dispose();
   foreach (var s in Shoes) s?.Dispose();
  }
 }

 readonly CharacterPack[] packs = new CharacterPack[2];
 int character;
 CharacterPack imported;
 public int Character { get => character; set => SetPack(value); }
 CharacterPack Active => imported ?? (packs[character] ??= new CharacterPack(character == 1));
 public bool UsesLumiCake => imported?.UsesLumiCake ?? (character == 0);

 static CharacterPack CreatePack(int character, IReadOnlyDictionary<string,byte[]> files) {
  if (character is not (0 or 1)) throw new InvalidDataException("动作布局只能是 Lumi 或 Gemini。");
  try { return new CharacterPack(character == 1, files); }
  catch (Exception e) when (files != null && e is not InvalidDataException) {
   throw new InvalidDataException("角色分层或动作图集无法读取。", e);
  }
 }

 public static void ValidatePack(int character, IReadOnlyDictionary<string,byte[]> files) {
  ArgumentNullException.ThrowIfNull(files);
  using var test = CreatePack(character, files);
 }

 public void SetPack(int character, IReadOnlyDictionary<string,byte[]> files=null) {
  // Decode before switching. A failed replacement cannot disturb the current pet.
  if (character is not (0 or 1)) throw new InvalidDataException("未知动作布局。");
  if (files == null) packs[character] ??= CreatePack(character, null);
  var next = files == null ? null : CreatePack(character, files);
  var old = imported;
  imported = next;
  this.character = character;
  old?.Dispose();
 }

 Bitmap auxA, auxB;
 void EnsureScratch(int w) {
  if (auxA != null && auxA.Width == w) return;
  auxA?.Dispose(); auxB?.Dispose();
  auxA = new Bitmap(w, w, PixelFormat.Format32bppPArgb);
  auxB = new Bitmap(w, w, PixelFormat.Format32bppPArgb);
 }

 public void Dispose() {
  dessert.Dispose();
  imported?.Dispose();
  auxA?.Dispose(); auxB?.Dispose();
  foreach (var p in packs) p?.Dispose();
 }

 public static double Ease(double x) { x = Clamp(x, 0, 1); return x * x * (3 - 2 * x); }
 static double S(double x, double a, double b) => Ease((x - a) / (b - a));
 static double Bell(double u) => Exp(-u * u);
 static Color C(string s) => ColorTranslator.FromHtml("#" + s);

 static GraphicsPath Shape(string d) {
  var p = new GraphicsPath(); F last = default; bool started = false;
  foreach (var segment in d.Split(';')) {
   var a = segment.Split(' ').Select(int.Parse).ToArray();
   F end = new(a[^2], a[^1]);
   if (a.Length == 6) p.AddBezier(last, new F(a[0], a[1]), new F(a[2], a[3]), end);
   else if (started) p.AddLine(last, end);
   last = end; started = true;
  }
  return p;
 }

 static uint Mix(uint a, uint b, uint f) {
  const uint m = 0xff00ff;
  return ((((a & m) * (256 - f) + (b & m) * f) >> 8) & m) | ((((a >> 8 & m) * (256 - f) + (b >> 8 & m) * f)) & 0xff00ff00);
 }

 // Fast premultiplied pixel cross-blend: dst = (1 - t) * dst + t * src (zero hard cuts!)
 static unsafe void CrossBlend(Bitmap dstBmp, Bitmap srcBmp, double t) {
  uint f = (uint)Clamp((int)Round(t * 256.0), 0, 256);
  if (f == 0) return;
  int w = dstBmp.Width, h = dstBmp.Height;
  var dd = dstBmp.LockBits(new(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppPArgb);
  var sd = srcBmp.LockBits(new(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
  uint* dp = (uint*)dd.Scan0, sp = (uint*)sd.Scan0;
  int count = w * h;
  if (f >= 256) {
   Buffer.MemoryCopy(sp, dp, count * 4L, count * 4L);
  } else {
   for (int i = 0; i < count; i++) {
    uint a = dp[i], b = sp[i];
    if (a == 0 && b == 0) continue;
    dp[i] = Mix(a, b, f);
   }
  }
  srcBmp.UnlockBits(sd);
  dstBmp.UnlockBits(dd);
 }

 Life life;
 readonly CelPlayer dessert = new();

 PetRig.PoseParams BuildIdlePose(Life s, bool isGemini) {
  double t = s.T, p = s.PatAge;
  double pet = S(p, 0, .27) * S(p, 2.34, 1.25);
  double dip = Bell((p - .16) / .092);
  double breath = Sin(1.78 * t - .25) + .18 * Sin(3.56 * t - .55);
  double slow = Sin(1.22 * t);
  double smile = S(p, .065, .24) * S(p, 1.87, 1.58);

  // Subtle anticipation prep when starting an activity!
  double prep = s.Fun.Busy && s.Fun.Blend < 0.95 ? (1.0 - s.Fun.Blend) * 0.45 : 0;
  double squash = s.SquashSpring + prep * 0.04;
  double headRise = pet * (22 + 12 * Cos(7.5 * p - 3.8)) - dip * 28;
  double wingFlap = 5.5 * Sin(1.65 * t) + pet * (15.5 + 11.5 * Sin(13.5 * p)) + 16 * s.Stretch - 16 * s.Sleep + 8 * s.Curiosity + 9 * s.Land;

  // The same transform must carry the base, detached parts and eyes to the screen edge.
  bool peek = s.Fun.Mode == Act.Peek;
  double peekShift = peek ? s.Fun.PeekOffset * 1470.0 : 0;
  double lean = peek ? -6.5 * s.Fun.Side * s.Fun.Blend : 0;
  return new PetRig.PoseParams {
   RootTx = (float)(4.5 * slow + 12 * pet * Cos((p - .53) * 6.0) + peekShift),
   RootTy = (float)(-s.HeightFactor * (101 + 7 * Cos(5.5 * t)) - 5.5 * breath - headRise * 0.25),
   RootRollDeg = (float)((s.Lift * (.129 * Clamp(s.Swing, -1.25, 1.25) + .034 * Sin(t * 4.8)) - s.Land * .026) * (180.0 / PI) + lean),
   RootScaleX = (float)(1.0 + squash * 0.34),
   RootScaleY = (float)(1.0 - squash * 0.85),
   AnchorX = 627f,
   AnchorY = 1230f,

   HeadRotDeg = (float)Clamp(s.HeadSpring, -12.5, 12.5),
   HeadDx = (float)(s.Sleep * 22 - s.Look * 18 - 16 * s.Pout + 8 * pet * Cos((p - .5) * 6.0)),
   HeadDy = (float)(s.Sleep * 26 + s.Nod * 22 - 14 * s.Stretch + 6 * s.Pout - headRise * 0.55 - 4 * breath),

   WingLDeg = (float)Clamp(wingFlap, -22, 24),
   WingRDeg = (float)Clamp(-wingFlap, -24, 22),
   EarLDeg = (float)(isGemini ? s.EarLDeg : s.EarLDeg * 0.55),
   EarRDeg = (float)(isGemini ? s.EarRDeg : s.EarRDeg * 0.55),
   AhogeDeg = (float)s.AhogeSpring,
   PendantDeg = (float)s.PendantSpring,
   RibbonDeg = (float)(6.5 * Sin(1.55 * t - 0.7) + 12 * pet * Sin(8.5 * p) - s.Swing * 14),
   TailHug = (float)s.TailWag,
   HairSway = (float)(0.65 * Sin(1.78 * t - 0.8) + 1.3 * pet * Sin(7.2 * p)),
   Breath = (float)breath,
   Pet = (float)pet,

   GazeX = (float)s.GazeX,
   GazeY = (float)s.GazeY,
   Blink = (float)s.Blink,
   Smile = (float)smile,
   Pout = (float)s.Pout,
   Yawn = (float)s.Yawn,
   Blush = (float)(s.Curiosity * 0.32 + pet * 0.65),
   StarGlint = (float)s.StarGlint,

  };
 }

 PetRig.PoseParams BuildAirPose(Life s, bool isGemini) {
  double t = s.T;
  double wave = Sin(t * 4.8);
  double kick = Sin(12.2 * t + .44 * wave);
  double arm = Sin(9.6 * t);
  double rollDeg = (s.Lift * (.129 * Clamp(s.Swing, -1.25, 1.25) + .034 * wave) - s.Land * .028) * (180.0 / PI);
  double wingFlap = 22 * Sin(t * 13.5 - .45);

  return new PetRig.PoseParams {
   RootTx = (float)(s.Swing * 18),
   RootTy = (float)(-s.HeightFactor * (98 + 7.5 * Cos(5.5 * t))),
   RootRollDeg = (float)rollDeg,
   RootScaleX = 1f,
   RootScaleY = 1f,
   AnchorX = 627f,
   AnchorY = 300f,

   HeadRotDeg = (float)Clamp(s.Swing * 7.5 + 2.2 * wave, -11, 11),
   HeadDx = (float)(s.Swing * 10),
   HeadDy = (float)(6 * Sin(t * 5.5)),

   WingLDeg = (float)wingFlap,
   WingRDeg = (float)(-wingFlap),
   EarLDeg = (float)(isGemini ? Clamp(-13 - 9 * s.Burst + 5 * wave, -22, 10) : 0),
   EarRDeg = (float)(isGemini ? Clamp(13 + 9 * s.Burst - 5 * wave, -10, 22) : 0),
   AhogeDeg = (float)Clamp(s.AhogeSpring * 1.15, -24, 24),
   PendantDeg = (float)Clamp(s.PendantSpring * 1.25, -24, 24),
   TailDeg = (float)Clamp(14 * Sin(5.2 * t - .65) + s.Swing * 14, -22, 22),
   LegLDeg = (float)Clamp(15 * kick + s.Swing * 9, -22, 22),
   LegRDeg = (float)Clamp(-15 * kick + s.Swing * 9, -22, 22),
   ArmWave = (float)(arm + s.Swing * 0.45),
   HairSway = (float)(0.75 * wave + s.Swing * 1.15),

   GazeX = (float)s.GazeX,
   GazeY = (float)s.GazeY,
   Blink = (float)s.Blink,
   Blush = 0.25f,
   StarGlint = (float)s.StarGlint,
  };
 }

 F ActivityMap(double x, double y, int cell, bool isGemini) {
  var a = life.Fun;
  double t = a.Time, phase = a.Phase;
  if (cell >= 4) return Seated(x, y, isGemini);
  if (a.Right && cell >= 2) x = 627 - x;
  double bob = 0;
  if (cell == 2) {
   // Lively, bouncy catgirl / dragon-girl walk stride!
   double step = Sin(phase), swing = Cos(phase);
   bob = 12 * step * step - 3.5 * Pow(Cos(phase - .28), 6);
   // Subtle energetic forward lean & torso sway with stride
   x += 4.5 * Sin(phase * 2) * S(y, 475, 290);
   // Flowing hair & tail bounce behind her!
   y += S(x, 345, 560) * Sin(phase - 1.25) * (isGemini ? 11.5 : 8.0);
   // Swinging sleeves
   x += S(y, 260, 340) * S(y, 465, 385) * -12 * Tanh((x - 222) / 32) * swing;
   // Hairpin / ribbon subtle bob
   y += Bell((x - 285) / 24) * Bell((y - 255) / 48) * 7.5 * Sin(phase);
  } else if (cell == 3) {
   if (!isGemini) {
    // Lumi: rhythmic dragon wing flapping + graceful glide phases!
    double glide = Hold(t / a.Duration, .30, .43, .57, .71);
    double flap = (1 - glide) * Sin(t * 10.8) + glide * .27;
    double wing = S(x, 267, 394) * S(y, 271, 142);
    double rot = wing * (flap * .18 + .035);
    double vx = x - 287, vy = y - 288;
    x += vx * (Cos(rot) - 1) - vy * Sin(rot);
    y += vx * Sin(rot) + vy * (Cos(rot) - 1);
    y += S(x, 340, 562) * S(y, 229, 356) * Sin(3.2 * t - x * .009) * 12;
    x += S(y, 379, 492) * 14 * Sin(5.2 * t - .5);
    bob = (1 - glide) * 6 * Sin(10.8 * t - .95) + 6.5 * Sin(t * 2.2);
   } else {
    // Gemini-chan: Ethereal Starlight Levitation (NO wing distortion! Flowing hair, tail, star-ribbons & buoyant hover!)
    bob = 9.5 * Sin(t * 3.1) + 3.2 * Cos(t * 6.2);
    // Gentle joyful floating pitch sway
    double tilt = 0.042 * Sin(t * 2.8 - 0.5);
    double ox = x - 260, oy = y - 280;
    x = 260 + ox * Cos(tilt) - oy * Sin(tilt);
    y = 280 + ox * Sin(tilt) + oy * Cos(tilt);
    // Streaming wavy hair & big fluffy cat tail billowing in starlight wind!
    double trail = S(x, 310, 565);
    y += trail * 13.5 * Sin(4.8 * t - x * 0.012);
    // Floating front arm & trailing legs gentle kick
    double legs = S(y, 435, 575);
    x += legs * 11 * Sin(5.4 * t - 0.6);
    y += S(x, 200, 75) * S(y, 230, 330) * 8.5 * Sin(4.2 * t);
   }
  }
  y += bob;
  return new F((float)(x * N / 627 - .5), (float)(y * N / 627 - .5));
 }

 void StepLegs(Bitmap frame, CharacterPack pack) {
  var a = life.Fun;
  bool isG = pack.IsGemini;
  using var layer = new Bitmap(frame.Width, frame.Height, PixelFormat.Format32bppPArgb);
  using (var g = Graphics.FromImage(layer)) {
   g.SmoothingMode = SmoothingMode.AntiAlias;
   g.InterpolationMode = InterpolationMode.HighQualityBicubic;
   g.ScaleTransform(frame.Width / 735f, frame.Width / 735f);
   g.TranslateTransform(54, 86);
   if (a.Right) { g.TranslateTransform(627, 0); g.ScaleTransform(-1, 1); }

   using var hem = new SolidBrush(C(isG ? "423664" : "956FA8"));
   g.FillEllipse(hem, isG ? 168 : 140, isG ? 442 : 448, isG ? 162 : 184, isG ? 54 : 67);

   for (int i = 1; i >= 0; i--) {
    double u = (a.Phase / (2 * PI) + i * .5) % 1;
    double stride = u < .5 ? 4 * u - 1 : 1 - 2 * Ease((u - .5) * 2);
    double up = u > .5 ? Pow(Sin(2 * PI * u), 2) : 0;
    float hip = isG ? (i == 0 ? 222 : 264) : (i == 0 ? 206 : 251);
    float foot = hip + (float)(stride * a.HalfStep);
    float ankle = (float)((isG ? 532 : 539) - up * 34);
    float rootY = (float)((isG ? 464 : 469) - 12 * Pow(Sin(a.Phase), 2) + 3.5 * Pow(Cos(a.Phase - .28), 6));
    float kneeX = (hip + foot) / 2 - (float)(up * 26), kneeY = (rootY + ankle) / 2;
    F[] bones = { new(hip, rootY), new(kneeX, kneeY), new(foot, ankle + 10) };

    float legW = isG ? 42 : 55, fillW = isG ? 37 : 50;
    using var outline = new Pen(C(isG ? "52305A" : "693C6A"), legW) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
    using var tights = new Pen(C(isG ? (i == 0 ? "FDE4DF" : "E6C1BC") : (i == 0 ? "F9E1E5" : "DCAFC5")), fillW) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
    g.DrawLines(outline, bones);
    g.DrawLines(tights, bones);

    var save = g.Save();
    g.TranslateTransform(foot, ankle);
    g.RotateTransform((float)(-17 * up));
    if (!isG) g.DrawImage(pack.Shoes[i], i == 0 ? -70 : -54, -33, 128, 124);
    else g.DrawImage(pack.Shoes[i], i == 0 ? -62 : -46, -34, 122, 118);
    g.Restore(save);
   }
   g.ResetTransform();
   g.DrawImageUnscaled(frame, 0, 0);
  }
  using var output = Graphics.FromImage(frame);
  output.CompositingMode = CompositingMode.SourceCopy;
  output.DrawImageUnscaled(layer, 0, 0);
 }

 unsafe void RenderActivityCell(Bitmap dst, CharacterPack pack, int cell) {
  Direct(life.Fun, cell, pack.IsGemini);
  int w = dst.Width;
  var tex = pack.Cells[cell];
  var d = dst.LockBits(new(0, 0, w, w), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
  uint* dp = (uint*)d.Scan0;
  const int step = 6;
  double unit = 1470.0 / w;
  Span<F> lines = stackalloc F[2 * (w / step + 3)];
  int row = lines.Length / 2;

  for (int j = 0; j < w + step; j += step) {
   int cur = (j / step % 2) * row, prev = row - cur;
   for (int i = 0; i < w + step; i += step)
    lines[cur + i / step] = ActivityMap(((i + .5) * unit - 108) * .5, ((j + .5) * unit - 172) * .5, cell, pack.IsGemini);
   if (j == 0) continue;
   for (int i = 0; i < w; i += step) {
    int k = i / step;
    F a = lines[prev + k], b = lines[prev + k + 1], c = lines[cur + k], e = lines[cur + k + 1];
    for (int y = j - step; y < Min(j, w); y++) {
     float v = (y - j + step) / (float)step;
     float x0 = a.X + (c.X - a.X) * v, y0 = a.Y + (c.Y - a.Y) * v;
     float sx = (b.X + (e.X - b.X) * v - x0) / step, sy = (b.Y + (e.Y - b.Y) * v - y0) / step;
     int rowOff = y * w;
     for (int x = i; x < Min(i + step, w); x++, x0 += sx, y0 += sy) {
      uint color = 0;
      if (x0 >= 0 && y0 >= 0 && x0 < N - 1 && y0 < N - 1) {
       int off = (int)y0 * N + (int)x0;
       uint f = (uint)((x0 - (int)x0) * 256);
       color = Mix(Mix((uint)tex[off], (uint)tex[off + 1], f), Mix((uint)tex[off + N], (uint)tex[off + N + 1], f), (uint)((y0 - (int)y0) * 256));
      }
      dp[rowOff + x] = (color >> 24) < 16 ? 0 : color;
     }
    }
   }
  }
  dst.UnlockBits(d);
  if (cell == 2) StepLegs(dst, pack);
 }

 void RenderBaseState(Bitmap dst, CharacterPack pack, Life state) {
  // Seamless IdleRig <-> AirRig dissolve (ZERO hard pop at Lift == 0.5!)
  double airMix = S(state.Lift, 0.16, 0.72);
  if (airMix <= 0.005) {
   pack.IdleRig.Render(dst, BuildIdlePose(state, pack.IsGemini));
  } else if (airMix >= 0.995) {
   pack.AirRig.Render(dst, BuildAirPose(state, pack.IsGemini));
  } else {
   EnsureScratch(dst.Width);
   pack.IdleRig.Render(dst, BuildIdlePose(state, pack.IsGemini));
   pack.AirRig.Render(auxB, BuildAirPose(state, pack.IsGemini));
   CrossBlend(dst, auxB, airMix);
  }
 }

 static void DrawGeminiStar(Graphics g, float x, float y, float radius, float rotDeg, Color fillCol, Color? rimCol = null) {
  var st = g.Save();
  g.TranslateTransform(x, y);
  g.RotateTransform(rotDeg);
  float inner = radius * 0.28f;
  using var path = new GraphicsPath();
  path.AddPolygon(new F[] {
   new(0, -radius), new(inner, -inner), new(radius, 0), new(inner, inner),
   new(0, radius), new(-inner, inner), new(-radius, 0), new(-inner, -inner)
  });
  using var b = new SolidBrush(fillCol);
  g.FillPath(b, path);
  if (rimCol is Color rc) {
   using var pen = new Pen(rc, Math.Max(1.6f, radius * 0.1f));
   g.DrawPath(pen, path);
  }
  g.Restore(st);
 }

 void DrawVfx(Bitmap frame, CharacterPack pack) {
  var a = life.Fun;
  double t = life.T, p = life.PatAge;
  int w = frame.Width;
  bool isG = pack.IsGemini;

  using var g = Graphics.FromImage(frame);
  g.SmoothingMode = SmoothingMode.AntiAlias;
  g.ScaleTransform(w / 1470f, w / 1470f);

  // 1. Gemini-chan Starlight Levitation & Holo-Chart & Galaxy Macaron Signature Sparkles!
  if (isG && a.Busy && a.Blend > 0.15) {
   if (a.Mode is Act.Fly or Act.Visit || (a.Mode == Act.Walk && a.Descending)) {
    // Iridescent 4-point Gemini starlight trail floating behind her!
    int dir = a.Right ? -1 : 1;
    Color[] palette = { Color.FromArgb(140, 224, 255), Color.FromArgb(255, 148, 212), Color.FromArgb(255, 224, 128) };
    for (int i = 0; i < 6; i++) {
     double u = (a.Time * 1.15 + i / 6.0) % 1.0;
     int alpha = (int)(235 * Sin(PI * u) * a.Blend);
     if (alpha < 8) continue;
     float sx = (float)(735 + dir * (240 + 410 * u));
     float sy = (float)(760 + Sin(u * 9 + i * 1.7) * 145 - 65 * u);
     float r = (float)((24 + 14 * (i % 2)) * (0.45 + 0.55 * Sin(PI * u)));
     var col = palette[i % palette.Length];
     DrawGeminiStar(g, sx, sy, r, (float)(u * 55 + i * 19), Color.FromArgb(alpha, col), Color.FromArgb(alpha / 2, 255, 255, 255));
    }
   } else if (a.Mode == Act.Read && a.Time > 3.9 && a.Time < 7.5) {
    // Glowing holographic constellation motes rising from her star-chart during breakthrough!
    for (int i = 0; i < 4; i++) {
     double u = ((a.Time - 3.9) * 0.72 + i * 0.24) % 1.0;
     int alpha = (int)(220 * Sin(PI * u) * a.Blend);
     float sx = (float)(620 + i * 95 + Sin(u * 7 + i) * 32);
     float sy = (float)(920 - u * 310);
     DrawGeminiStar(g, sx, sy, (float)(20 + 10 * Sin(PI * u)), (float)(u * 40), Color.FromArgb(alpha, i % 2 == 0 ? 255 : 152, i % 2 == 0 ? 228 : 225, i % 2 == 0 ? 128 : 255));
    }
   } else if (a.Mode == Act.Cake && a.Time > 4.2) {
    // Blissful galaxy-macaron celebration hearts + 4-point stars!
    for (int i = 0; i < 3; i++) {
     double u = Clamp((a.Time - 4.25 - i * .26) / 1.15, 0, 1);
     if (u <= 0 || u >= 1) continue;
     int alpha = (int)(235 * Sin(PI * u) * a.Blend);
     float sx = (float)(i == 1 ? 260 - u * 110 : 1190 + u * 125 - (i == 2 ? 120 : 0));
     float sy = (float)(560 - u * 320);
     if (i == 2) DrawGeminiStar(g, sx, sy, 34f, (float)(u * 65), Color.FromArgb(alpha, 255, 224, 130), Color.FromArgb(alpha, 255, 255, 255));
     else {
      using var pink = new SolidBrush(Color.FromArgb(alpha, 255, 118, 172));
      var z = g.Save(); g.TranslateTransform(sx, sy); g.ScaleTransform(.62f, .62f);
      using var path = Shape("0 38;-88 -18 -23 -64 0 -23;23 -64 88 -18 0 38");
      g.FillPath(pink, path); g.Restore(z);
     }
    }
   }
  } else if (!isG && a.Cell == 11 && a.Time > 4.19 && a.Blend > 0.2) {
   for (int i = 0; i < 2; i++) {
    double u = Clamp((a.Time - 4.19 - i * .24) / .98, 0, 1);
    float x = (float)(i == 1 ? 250 - u * 102 : 1010 + u * 120), y = (float)(500 - u * 360);
    using var pink = new SolidBrush(Color.FromArgb((int)(214 * Sin(PI * u)), 245, 111, 147));
    var z = g.Save(); g.TranslateTransform(x, y); g.ScaleTransform(.58f, .58f);
    using var path = Shape("0 38;-88 -18 -23 -64 0 -23;23 -64 88 -18 0 38");
    g.FillPath(pink, path); g.Restore(z);
   }
  }

  // 2. Landing dust / starlight puffs & Grab startle sparks!
  if (life.Land > .02 || life.Burst > 0) {
   for (int side = -1; side <= 1; side += 2) {
    if (life.Land > .02) {
     float h = (float)life.Land;
     if (!isG) {
      using var dot = new SolidBrush(Color.FromArgb((int)(205 * h), 247, 218, 255));
      for (int j = 0; j < 3; j++) {
       float r = h * (30 - 6 * j);
       g.FillEllipse(dot, 735 + side * (324 + 70 * j + 80 * (1 - h)) - r, 1350 - r - 21 * j, 2 * r, 2 * r);
      }
     } else {
      for (int j = 0; j < 3; j++) {
       float r = h * (32 - 6 * j);
       float sx = 735 + side * (320 + 75 * j + 85 * (1 - h));
       float sy = 1345 - 24 * j;
       DrawGeminiStar(g, sx, sy, r, side * 18 * (1 - h), Color.FromArgb((int)(225 * h), j == 1 ? 255 : 168, j == 1 ? 225 : 210, 255));
      }
     }
    }
    if (life.Burst > 0) {
     using var edge = new Pen(Color.FromArgb((int)(235 * life.Burst), isG ? 255 : 241, isG ? 196 : 161, isG ? 102 : 100), 9) { StartCap = LineCap.Round, EndCap = LineCap.Round };
     for (int j = 0; j < 3; j++)
      g.DrawLine(edge, 735 + side * (443 - j * 27), 482 - j * 70, 735 + side * (499 - j * 39), 475 - j * 91);
    }
   }
  }

  // 3. Sleep bubble & dreamy Zzz
  if (life.Droplet > .005) {
   double b = .5 + .5 * Sin(t * 1.89);
   float radius = (float)((29 + 27 * b) * life.Droplet);
   float px = (float)(732 + radius * .56), py = (float)(806 - radius * .68 - 9 * b);
   var box = new RectangleF(px - radius, py - radius, 2 * radius, 2 * radius);
   using var fill = new LinearGradientBrush(box, Color.FromArgb(125, 255, 255, 255), Color.FromArgb(194, isG ? 148 : 161, isG ? 186 : 193, 255), 75f);
   using var rim = new Pen(Color.FromArgb(210, isG ? 124 : 157, isG ? 138 : 143, isG ? 225 : 210), 4);
   g.FillEllipse(fill, box); g.DrawEllipse(rim, box);
   g.FillEllipse(Brushes.White, px - radius * .63f, py - radius * .65f, radius * .58f, radius * .4f);
   using var font = new Font("Georgia", 48, FontStyle.Bold, GraphicsUnit.Pixel);
   using var zBrush = new SolidBrush(Color.FromArgb((int)(life.Droplet * 215), isG ? 108 : 128, isG ? 114 : 94, isG ? 226 : 182));
   for (int i = 0; i < 3; i++) {
    double u = (t * .37 + i / 3.0) % 1;
    zBrush.Color = Color.FromArgb((int)(life.Droplet * 245 * Sin(PI * u)), isG ? 118 : 138, isG ? 124 : 91, isG ? 232 : 175);
    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
    g.DrawString(i == 1 ? "Z" : "z", font, zBrush, (float)(1050 + 155 * u + 18 * Sin(8 * u)), (float)(443 - 310 * u));
   }
  }

  // 4. Patting Joy VFX (Rosy Hearts for Lumi; Iridescent 4-Point Gemini Stars + Hearts for 哈基米!)
  if (p > 0 && p < 2.6) {
   using var heart = Shape("0 38;-88 -18 -23 -64 0 -23;23 -64 88 -18 0 38");
   Color[] starCols = { Color.FromArgb(138, 224, 255), Color.FromArgb(255, 134, 198), Color.FromArgb(255, 218, 118) };
   for (int i = 0; i < 6; i++) {
    double u = (p - .14 - i * .165) / 1.38;
    if (u <= 0 || u >= 1) continue;
    int alpha = (int)(248 * S(u, 0, .13) * S(u, 1, .65));
    float sx = (float)(735 + (i % 2 == 0 ? 1 : -1) * (460 + 98 * u + 28 * Sin(u * 7 + i)));
    float sy = (float)(570 - 385 * u - i * 18);
    float size = (float)(.55 + .5 * Sin(i * 2 + 1) * .65 + .38 * Sin(u * PI));
    if (isG && i % 2 == 0) {
     var sc = starCols[(i / 2) % starCols.Length];
     DrawGeminiStar(g, sx, sy, 46f * size, (float)(Sin(i + u * 5) * 32), Color.FromArgb(alpha, sc), Color.FromArgb(alpha, 255, 255, 255));
    } else {
     var save = g.Save();
     g.TranslateTransform(sx, sy);
     g.RotateTransform((float)(Sin(i + u * 6) * 20));
     g.ScaleTransform(size, size);
     using var brush = new SolidBrush(Color.FromArgb(alpha, isG ? 255 : 255, isG ? 105 : 112, isG ? 178 : 151));
     g.FillPath(brush, heart);
     g.Restore(save);
    }
   }
  }
 }

 public void Draw(Bitmap frame, Life state) {
  if (frame.Width != frame.Height || frame.Width > 4096) throw new ArgumentException("桌宠画布必须是正方形。");
  life = state;
  var pack = Active;
  var a = state.Fun;
  int w = frame.Width;

  // Special case: Lumi's 198-frame CelPlayer Cake animation (now with smooth entry/exit crossfade!)
  if (pack.UsesLumiCake && a.Mode == Act.Cake) {
   int celIdx = Math.Clamp((int)(a.Time * CakeCel.Fps), 0, CakeCel.Count - 1);
   if (a.Blend >= 0.99) {
    dessert.Show(frame, celIdx);
   } else {
    EnsureScratch(w);
    RenderBaseState(frame, pack, state);
    dessert.Show(auxA, celIdx);
    CrossBlend(frame, auxA, a.Blend);
   }
   return;
  }
  dessert.Dispose();

  // Activity Mode with DOUBLE smooth cross-blending:
  // (1) PrevCell <-> Cell smooth crossfade inside activities (zero 1-frame snap!)
  // (2) IdleRig <-> Activity smooth entry & exit dissolve (zero 0.28 hard pop!)
  if (a.Cell >= 0 && a.Blend > 0.005) {
   EnsureScratch(w);
   Bitmap actTarget = a.Blend >= 0.995 ? frame : auxA;

   if (a.PrevCell >= 0 && a.CellBlend < 0.995) {
    RenderActivityCell(actTarget, pack, a.PrevCell);
    RenderActivityCell(auxB, pack, a.Cell);
    CrossBlend(actTarget, auxB, a.CellBlend);
   } else {
    RenderActivityCell(actTarget, pack, a.Cell);
   }

   if (a.Blend < 0.995) {
    RenderBaseState(frame, pack, state);
    CrossBlend(frame, actTarget, a.Blend);
   }
   DrawVfx(frame, pack);
   return;
  }

  // Standard Live2D-Rigged Idle / Air / Peek / Sleep / Pat / Pout Rendering!
  RenderBaseState(frame, pack, state);
  DrawVfx(frame, pack);
 }
}
