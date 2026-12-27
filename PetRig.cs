using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO.Compression;
using System.Text.Json;
using static System.MathF;
using F = System.Drawing.PointF;

sealed class PetRig : IDisposable {
 const int BaseSize = 627;
 const float DesignSize = 1254f;
 const float BaseScale = BaseSize / DesignSize;

 sealed class RigJson {
  public int designSize { get; set; }
  public float scale { get; set; }
  public float[] neck { get; set; }
  public EyesJson eyes { get; set; }
  public LayerJson[] layers { get; set; }
 }
 sealed class EyesJson {
  public EyeJson left { get; set; }
  public EyeJson right { get; set; }
 }
 sealed class EyeJson {
  public float[] iris_center { get; set; }
  public float[] iris_radii { get; set; }
  public float angle { get; set; }
  public float[][] aperture_poly { get; set; }
 }
 sealed class LayerJson {
  public string name { get; set; }
  public string parent { get; set; }
  public string file { get; set; }
  public int x { get; set; }
  public int y { get; set; }
  public int w { get; set; }
  public int h { get; set; }
  public float px { get; set; }
  public float py { get; set; }
 }

 public sealed class Part : IDisposable {
  public string Name, Parent;
  public float X, Y, W, H, Px, Py;
  public Bitmap Image;
  public void Dispose() => Image?.Dispose();
 }

 public sealed class EyeSpec {
  public float Cx, Cy, Rx, Ry, Angle;
  public F[] Aperture;
 }

 readonly int[] basePixels = new int[BaseSize * BaseSize];
 readonly List<Part> backParts = new();
 readonly List<Part> frontParts = new();
 Part irisL, irisR;
 public EyeSpec LeftEye { get; private set; }
 public EyeSpec RightEye { get; private set; }
 public float NeckX { get; private set; }
 public float NeckY { get; private set; }
 public bool IsGemini { get; }
 public bool IsAir { get; }

 internal static Stream Asset(IReadOnlyDictionary<string,byte[]> files, string name, string resource) {
  if (files == null) return typeof(PetRig).Assembly.GetManifestResourceStream(resource)
   ?? throw new FileNotFoundException("内置动作素材缺失。", resource);
  if (!files.TryGetValue(name, out var data) || data == null || data.Length is < 1 or > 8 * 1024 * 1024)
   throw new InvalidDataException($"动作包内 {name} 缺失或超过 8 MiB。");
  return new MemoryStream(data, false);
 }

 static byte[] Unpack(ZipArchiveEntry entry, int limit) {
  if (entry.Length < 1 || entry.Length > limit) throw new InvalidDataException("分层文件过大或为空。");
  using var input = entry.Open();
  var data = new byte[(int)entry.Length];
  input.ReadExactly(data);
  if (input.ReadByte() != -1) throw new InvalidDataException("分层文件实际大小不符。");
  return data;
 }

 // Verify dimensions before decoding. Pack images are rasterized into owned,
 // fixed-format buffers before any pixel sampling or disposal of the source.
 internal static Bitmap Png(Stream stream, int width, int height, bool scaled=false) {
  Span<byte> header = stackalloc byte[33];
  stream.ReadExactly(header);
  int w = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(header[16..]);
  int h = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(header[20..]);
  if (!header[..8].SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}) ||
      System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(header[8..]) != 13 ||
      !header[12..16].SequenceEqual("IHDR"u8) || w is < 1 or > 1254 || h is < 1 or > 1254 ||
      (scaled ? Abs(2*w-width)>1 || Abs(2*h-height)>1 : w != width || h != height))
   throw new InvalidDataException("动作包 PNG 格式或尺寸不匹配。");
  stream.Position = 0;
  using var raw = Image.FromStream(stream, false, true);
  if (raw.Width != w || raw.Height != h || raw.RawFormat.Guid != ImageFormat.Png.Guid)
   throw new InvalidDataException("PNG 读取结果与图像头不符。");
  var bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
  try {
   using var g = Graphics.FromImage(bmp);
   g.CompositingMode = CompositingMode.SourceCopy;
   g.DrawImageUnscaled(raw, 0, 0);
   return bmp;
  } catch { bmp.Dispose(); throw; }
 }

 static bool Coordinate(float value) => float.IsFinite(value) && value >= 0 && value <= DesignSize;
 static bool PointOk(float[] p) => p is {Length:2} && Coordinate(p[0]) && Coordinate(p[1]);
 static bool EyeOk(EyeJson e) => e != null && PointOk(e.iris_center) && PointOk(e.iris_radii)
  && e.iris_radii.All(r=>r>0 && r<=300) && float.IsFinite(e.angle) && Abs(e.angle)<=360
  && e.aperture_poly is {Length:>=3 and <=128} && e.aperture_poly.All(PointOk)
  && e.aperture_poly.Select(p=>(p[0],p[1])).Distinct().Count()>=3;

 public PetRig(bool isGemini, bool isAir, IReadOnlyDictionary<string,byte[]> files) {
  IsGemini = isGemini;
  IsAir = isAir;
  string pose = isAir ? "air" : "idle";
  string role = isGemini ? "gemini" : "lumi";
  using var stream = Asset(files, $"rig_{pose}.zip", $"Lumi.Assets.rig_{role}_{pose}.zip");
  using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
  if (zip.Entries.Count is < 4 or > 35) throw new InvalidDataException("分层文件数量不正确。");
  var entries = new Dictionary<string,ZipArchiveEntry>(StringComparer.Ordinal);
  long bytes = 0;
  foreach (var entry in zip.Entries) {
   if (entry.FullName.Length is < 1 or > 80 || entry.Name != entry.FullName ||
       entry.FullName.IndexOfAny(['/', '\\', ':', '\0']) >= 0 ||
       !entries.TryAdd(entry.FullName, entry) || entry.Length is < 1 or > 2097152 ||
       (bytes += entry.Length) > 8 * 1024 * 1024)
    throw new InvalidDataException("无效的分层文件或解压大小超过限制。");
  }
  if (!entries.Remove("rig.json", out var descriptor)) throw new InvalidDataException("缺少 rig.json。");
  var meta = JsonSerializer.Deserialize<RigJson>(Unpack(descriptor, 65536), new JsonSerializerOptions{MaxDepth=12});
  if (meta == null || meta.designSize != DesignSize || meta.scale != BaseScale || !PointOk(meta.neck)
      || !EyeOk(meta.eyes?.left) || !EyeOk(meta.eyes?.right) || meta.layers is not {Length:>=3 and <=32})
   throw new InvalidDataException("分层画布、颈部或眼睛参数无效。");
  var names = new HashSet<string>(StringComparer.Ordinal);
  foreach (var l in meta.layers) {
   if (l == null || string.IsNullOrWhiteSpace(l.name) || l.name.Length > 48 || !names.Add(l.name)
       || l.parent is not (null or "" or "head" or "body") || l.file != l.name + ".png" || !entries.ContainsKey(l.file)
       || l.w is < 1 or > 1254 || l.h is < 1 or > 1254 || l.x < 0 || l.y < 0
       || l.x > 1254 - l.w || l.y > 1254 - l.h || !Coordinate(l.px) || !Coordinate(l.py))
    throw new InvalidDataException("图层缺失、重复或坐标超出画布。");
  }
  if (!names.Contains("base") || !names.Contains("iris_l") || !names.Contains("iris_r"))
   throw new InvalidDataException("分层动作必须包含 base、iris_l 和 iris_r。");

  NeckX = meta.neck[0];
  NeckY = meta.neck[1];
  LeftEye = MakeEye(meta.eyes.left);
  RightEye = MakeEye(meta.eyes.right);

  try {
   bool passedBase = false;
   foreach (var l in meta.layers) {
    entries.Remove(l.file, out var file);
    using var input = new MemoryStream(Unpack(file, 2097152), false);
    var bmp = Png(input, l.w, l.h, true);
    if (l.name == "base") {
     passedBase = true;
     using (bmp) LoadBase(bmp, l);
     continue;
    }
    var part = new Part {
     Name = l.name, Parent = l.parent ?? "",
     X = l.x, Y = l.y, W = l.w, H = l.h,
     Px = l.px, Py = l.py, Image = bmp
    };
    if (l.name == "iris_l") irisL = part;
    else if (l.name == "iris_r") irisR = part;
    else if (!passedBase) backParts.Add(part);
    else frontParts.Add(part);
   }
   // The original author also includes two optional eye aperture masks.
   foreach (var item in entries) {
    if (item.Key is not ("ap_l.png" or "ap_r.png")) throw new InvalidDataException("分层包含未使用文件。");
    using var input = new MemoryStream(Unpack(item.Value, 2097152), false);
    using var mask = Png(input, BaseSize, BaseSize);
   }
  } catch { Dispose(); throw; }
 }

 void LoadBase(Bitmap bmp, LayerJson layer) {
  using var full = new Bitmap(BaseSize, BaseSize, PixelFormat.Format32bppPArgb);
  using (var g = Graphics.FromImage(full)) {
   g.CompositingMode = CompositingMode.SourceCopy;
   g.InterpolationMode = InterpolationMode.HighQualityBicubic;
   g.DrawImage(bmp, new RectangleF(layer.x * BaseScale, layer.y * BaseScale, layer.w * BaseScale, layer.h * BaseScale));
  }
  var data = full.LockBits(new(0, 0, BaseSize, BaseSize), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
  try {
   if (data.Stride != BaseSize * 4) throw new InvalidDataException("无效的分层图像布局。");
   System.Runtime.InteropServices.Marshal.Copy(data.Scan0, basePixels, 0, basePixels.Length);
  } finally { full.UnlockBits(data); }
  if (!basePixels.Any(c => (uint)c >> 24 >= 10)) throw new InvalidDataException("角色底图不可全透明。");
 }

 static EyeSpec MakeEye(EyeJson e) => new() {
  Cx = e.iris_center[0], Cy = e.iris_center[1],
  Rx = e.iris_radii[0], Ry = e.iris_radii[1],
  Angle = e.angle,
  Aperture = e.aperture_poly.Select(p => new F(p[0], p[1])).ToArray()
 };

 public void Dispose() {
  foreach (var p in backParts) p.Dispose();
  foreach (var p in frontParts) p.Dispose();
  irisL?.Dispose();
  irisR?.Dispose();
 }

 public struct PoseParams {
  public float RootTx, RootTy, RootRollDeg, RootScaleX, RootScaleY, AnchorX, AnchorY;
  public float HeadRotDeg, HeadDx, HeadDy;
  public float WingLDeg, WingRDeg;
  public float EarLDeg, EarRDeg;
  public float AhogeDeg, PendantDeg, RibbonDeg, TailDeg;
  public float LegLDeg, LegRDeg, ArmWave;
  public float HairSway, Breath, Pet, TailHug;
  public float GazeX, GazeY, Blink, Smile, Pout, Yawn, Blush, StarGlint;
 }

 static float Smoothstep(float x, float a, float b) {
  float u = Math.Clamp((x - a) / (b - a), 0f, 1f);
  return u * u * (3f - 2f * u);
 }
 static float Bell(float u) => Exp(-u * u);

 static uint Mix(uint a, uint b, uint f) {
  const uint m = 0xff00ff;
  return ((((a & m) * (256 - f) + (b & m) * f) >> 8) & m) | ((((a >> 8 & m) * (256 - f) + (b >> 8 & m) * f)) & 0xff00ff00);
 }

 static uint BlendOver(uint dst, uint src) {
  uint sa = src >> 24;
  if (sa == 0) return dst;
  if (sa == 255) return src;
  uint inv = 255 - sa;
  uint db = dst & 0xff, dg = (dst >> 8) & 0xff, dr = (dst >> 16) & 0xff, da = dst >> 24;
  uint sb = src & 0xff, sg = (src >> 8) & 0xff, sr = (src >> 16) & 0xff;
  uint ob = Math.Min(255u, sb + ((db * inv + 127) / 255));
  uint og = Math.Min(255u, sg + ((dg * inv + 127) / 255));
  uint or_ = Math.Min(255u, sr + ((dr * inv + 127) / 255));
  uint oa = Math.Min(255u, sa + ((da * inv + 127) / 255));
  return ob | (og << 8) | (or_ << 16) | (oa << 24);
 }

 static Matrix BuildRootMatrix(in PoseParams p, int frameW) {
  var m = new Matrix();
  float s = frameW / 1470f;
  m.Scale(s, s);
  m.Translate(108f + p.RootTx, 172f + p.RootTy);
  m.Translate(p.AnchorX, p.AnchorY);
  if (Abs(p.RootRollDeg) > 1e-3f) m.Rotate(p.RootRollDeg);
  if (Abs(p.RootScaleX - 1f) > 1e-4f || Abs(p.RootScaleY - 1f) > 1e-4f) m.Scale(p.RootScaleX, p.RootScaleY);
  m.Translate(-p.AnchorX, -p.AnchorY);
  return m;
 }

 Matrix BuildHeadMatrix(in PoseParams p, Matrix root) {
  var m = root.Clone();
  m.Translate(NeckX + p.HeadDx, NeckY + p.HeadDy);
  if (Abs(p.HeadRotDeg) > 1e-3f) m.Rotate(p.HeadRotDeg);
  m.Translate(-NeckX, -NeckY);
  return m;
 }

 float PartAngle(string name, in PoseParams p) => name switch {
  "wing_l" => p.WingLDeg,
  "wing_r" => p.WingRDeg,
  "ear_l" => p.EarLDeg,
  "ear_r" => p.EarRDeg,
  "ahoge" => p.AhogeDeg,
  "pendant" => p.PendantDeg,
  "ribbon_r" => p.RibbonDeg,
  "tail" => p.TailDeg,
  "leg_l" => p.LegLDeg,
  "leg_r" => p.LegRDeg,
  _ => 0f
 };

 void DrawPart(Graphics g, Part part, Matrix parentMat, float angleDeg, float dx = 0f, float dy = 0f) {
  var st = g.Save();
  using var m = parentMat.Clone();
  m.Translate(part.Px + dx, part.Py + dy);
  if (Abs(angleDeg) > 1e-3f) m.Rotate(angleDeg);
  m.Translate(-part.Px, -part.Py);
  g.Transform = m;
  g.DrawImage(part.Image, new RectangleF(part.X, part.Y, part.W, part.H));
  g.Restore(st);
 }

 F MapBaseToSource(float x, float y, in PoseParams p) {
  // Inverse root transform (from 1254 design space)
  x -= p.RootTx;
  y -= p.RootTy;

  float ox = x - p.AnchorX, oy = y - p.AnchorY;
  if (Abs(p.RootRollDeg) > 1e-3f) {
   float rad = -p.RootRollDeg * (PI / 180f);
   float c = Cos(rad), s = Sin(rad);
   float rx = ox * c - oy * s;
   float ry = ox * s + oy * c;
   ox = rx; oy = ry;
  }
  if (Abs(p.RootScaleX - 1f) > 1e-4f) ox /= p.RootScaleX;
  if (Abs(p.RootScaleY - 1f) > 1e-4f) oy /= p.RootScaleY;
  x = p.AnchorX + ox;
  y = p.AnchorY + oy;

  // 100% rigid head zone above neck (matches BuildHeadMatrix pixel-for-pixel!), smoothly skinning into torso/hair below!
  float wHead = Smoothstep(y, NeckY + (IsAir ? 140f : 185f), NeckY - 22f);
  if (Abs(p.HeadRotDeg) > 1e-3f || Abs(p.HeadDx) > 1e-3f || Abs(p.HeadDy) > 1e-3f) {
   float ang = -p.HeadRotDeg * (PI / 180f) * wHead;
   float c = Cos(ang), s = Sin(ang);
   float qx = x - (NeckX + p.HeadDx * wHead);
   float qy = y - (NeckY + p.HeadDy * wHead);
   x = NeckX + qx * c - qy * s;
   y = NeckY + qx * s + qy * c;
  }

  // Subtle organic secondary flow on lower hair, torso breathing, hugged tail & air sleeves (NEVER touches face/eyes!)
  float lowerMask = 1f - wHead;
  if (!IsAir) {
   // Gentle ribcage breathing lift in torso zone
   float upper = Smoothstep(y, 1140f, 640f) * lowerMask;
   y += upper * p.Breath * 6.5f;
   // Flowing lower hair curl sway (outside torso center)
   float ax = Abs(x - 627f);
   float hair = Smoothstep(ax, 275f, 495f) * Smoothstep(y, 640f, 960f) * Smoothstep(y, 1225f, 1020f);
   x += hair * (p.HairSway * 11f + p.Pet * 10f * Sin(y * 0.008f));
   // Hugged tail gentle bounce & cuddle breathing
   float tailZone = Bell((x - 400f) / 245f) * Bell((y - 915f) / 195f) * lowerMask;
   x += tailZone * p.TailHug * 11f;
   y += tailZone * (p.Breath * 4.5f + Abs(p.TailHug) * 7f);
  } else {
   // Air mode: smooth waving sleeves & trailing lower hair inertia!
   float ax = Abs(x - 627f);
   float side = x < 627f ? -1f : 1f;
   float sleeve = Smoothstep(ax, 145f, 345f) * Smoothstep(y, 540f, 650f) * Smoothstep(y, 865f, 755f);
   y += sleeve * side * p.ArmWave * 36f;
   x += sleeve * side * Abs(p.ArmWave) * 7f;
   float airHair = Smoothstep(y, 580f, 980f) * lowerMask;
   x += airHair * p.HairSway * 28f;
  }

  return new F(x * BaseScale - 0.5f, y * BaseScale - 0.5f);
 }

 static Color Hex(string h) => ColorTranslator.FromHtml("#" + h);

 void DrawLiveFace(Graphics g, in PoseParams p, Matrix headMat) {
  var saved = g.Save();
  g.Transform = headMat;
  g.SmoothingMode = SmoothingMode.AntiAlias;
  g.InterpolationMode = InterpolationMode.HighQualityBicubic;

  // 1. Draw real extracted starry irises clipped strictly to each eye's exact sclera aperture!
  DrawEyeIrisAndLid(g, LeftEye, irisL, p, isRight: false);
  DrawEyeIrisAndLid(g, RightEye, irisR, p, isRight: true);

  // 2. Soft dynamic warm cheek blush on pat / curiosity / happy / pout
  float blush = Math.Clamp(p.Blush + p.Smile * 0.85f + p.Pout * 0.45f, 0f, 1.2f);
  if (blush > 0.03f) {
   using var bBrush = new SolidBrush(Color.FromArgb((int)(56 * Math.Min(1f, blush)), 255, 108, 142));
   float lx = LeftEye.Cx + 6f, ly = LeftEye.Cy + 40f;
   float rx = RightEye.Cx - 4f, ry = RightEye.Cy + 38f;
   g.FillEllipse(bBrush, lx - 36f, ly - 15f, 72f, 30f);
   g.FillEllipse(bBrush, rx - 35f, ry - 14f, 70f, 28f);
  }

  // 3. Expressive animated mouth (only in Idle — Air already has adorable surprised :o mouth!)
  if (!IsAir) {
   float mx = IsGemini ? 694f : 700f;
   float my = IsGemini ? 538f : 546f;
   float mAng = IsGemini ? -13f : -15f;
   if (p.Pout > 0.08f) {
    float k = Math.Clamp(p.Pout, 0f, 1f);
    var st = g.Save();
    g.TranslateTransform(mx, my);
    g.RotateTransform(mAng);
    using var skin = new SolidBrush(Color.FromArgb((int)(255 * k), 254, 236, 234));
    g.FillEllipse(skin, -36f, -18f, 72f, 36f);
    using var pen = new Pen(Color.FromArgb((int)(255 * k), 156, 68, 96), 5.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
    g.DrawBezier(pen, -16f, 4f, -7f, -11f, 7f, -11f, 16f, 4f);
    g.Restore(st);
    // Cute angled grumpy eyebrows!
    using var brow = new Pen(Color.FromArgb((int)(245 * k), IsGemini ? 88 : 132, IsGemini ? 52 : 64, IsGemini ? 128 : 104), 6.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
    g.DrawLine(brow, LeftEye.Cx + 42f, LeftEye.Cy - 60f, LeftEye.Cx + 84f, LeftEye.Cy - 45f);
    g.DrawLine(brow, RightEye.Cx - 30f, RightEye.Cy - 46f, RightEye.Cx - 74f, RightEye.Cy - 24f);
   } else if (p.Smile > 0.08f) {
    float k = Math.Clamp(p.Smile, 0f, 1f);
    var st = g.Save();
    g.TranslateTransform(mx, my);
    g.RotateTransform(mAng);
    using var skin = new SolidBrush(Color.FromArgb((int)(255 * Min(1f, k * 1.4f)), 254, 236, 234));
    g.FillEllipse(skin, -34f, -14f, 68f, 32f);
    g.ScaleTransform(1f, 0.25f + 0.75f * k);
    using var mouth = new GraphicsPath();
    mouth.AddBezier(-24f, -4f, -10f, 2f, 10f, 2f, 24f, -4f);
    mouth.AddBezier(24f, -4f, 19f, 33f, -19f, 33f, -24f, -4f);
    using var deep = new SolidBrush(Hex("993F62"));
    g.FillPath(deep, mouth);
    var mClip = g.Save();
    g.SetClip(mouth);
    using var tongue = new SolidBrush(Hex("FF9AA8"));
    g.FillEllipse(tongue, -20f, 8f, 40f, 24f);
    // Cute tiny fang on Lumi, sweet white tooth highlight on Gemini
    g.FillPolygon(Brushes.White, new F[] { new(11f, -3f), new(19f, -3f), new(16f, 5f) });
    g.Restore(mClip);
    using var rim = new Pen(Hex("742E4C"), 2.6f);
    g.DrawPath(rim, mouth);
    g.Restore(st);
   } else if (p.Yawn > 0.08f) {
    float k = Math.Clamp(p.Yawn, 0f, 1f);
    var st = g.Save();
    g.TranslateTransform(mx, my + 2f);
    g.RotateTransform(mAng);
    using var skin = new SolidBrush(Color.FromArgb((int)(255 * k), 254, 236, 234));
    g.FillEllipse(skin, -32f, -14f, 64f, 30f);
    float rx = 7f + 7f * k, ry = 5f + 11f * k;
    using var deep = new SolidBrush(Hex("A44564"));
    using var inner = new SolidBrush(Hex("FF9CA8"));
    g.FillEllipse(deep, -rx, -ry, rx * 2, ry * 2);
    g.FillEllipse(inner, -rx * 0.72f, -ry * 0.45f, rx * 1.44f, ry * 1.2f);
    g.Restore(st);
   }
  }

  // 4. Delicate holographic 4-point star glint on Gemini-chan's signature hairpin!
  if (IsGemini && p.StarGlint > 0.02f) {
   float gx = IsAir ? 830f : 842f;
   float gy = IsAir ? 275f : 272f;
   float a = Math.Clamp(p.StarGlint, 0f, 1f);
   float sz = 16f + 22f * a;
   var st = g.Save();
   g.TranslateTransform(gx, gy);
   g.RotateTransform(14f + 24f * a);
   using var star = new GraphicsPath();
   star.AddPolygon(new F[] {
    new(0, -sz), new(sz * 0.22f, -sz * 0.22f), new(sz, 0), new(sz * 0.22f, sz * 0.22f),
    new(0, sz), new(-sz * 0.22f, sz * 0.22f), new(-sz, 0), new(-sz * 0.22f, -sz * 0.22f)
   });
   using var glow = new SolidBrush(Color.FromArgb((int)(210 * a), 255, 252, 240));
   g.FillPath(glow, star);
   g.Restore(st);
  }

  g.Restore(saved);
 }

 void DrawEyeIrisAndLid(Graphics g, EyeSpec eye, Part iris, in PoseParams p, bool isRight) {
  if (iris == null) return;
  using var apPath = new GraphicsPath();
  apPath.AddPolygon(eye.Aperture);

  // Clip iris strictly inside exact anatomical sclera opening
  var clipState = g.Save();
  g.SetClip(apPath, CombineMode.Intersect);

  // Subtle iris dilation when happy/curious & smooth 2D gaze offset!
  float gx = Math.Clamp(p.GazeX, -1f, 1f) * 11.5f;
  float gy = Math.Clamp(p.GazeY, -1f, 1f) * 6.5f;
  float scale = 1f + p.Blush * 0.03f;
  if (p.Blink < 0.96f && p.Smile < 0.92f) {
   var iSt = g.Save();
   g.TranslateTransform(eye.Cx + gx, eye.Cy + gy);
   if (Abs(scale - 1f) > 1e-3f) g.ScaleTransform(scale, scale);
   g.TranslateTransform(-eye.Cx, -eye.Cy);
   g.DrawImage(iris.Image, new RectangleF(iris.X, iris.Y, iris.W, iris.H));
   g.Restore(iSt);
  }
  g.Restore(clipState);

  // Smooth Live2D Eyelid & Curved Tapered Eyelash (for blinking, sleep, and joyful smiling eyes!)
  float k = Max(p.Blink, p.Smile);
  if (k <= 0.015f) return;
  bool joy = p.Smile >= p.Blink && p.Smile > 0.05f;

  var lidState = g.Save();
  // Inflate clip slightly above upper lash so closing lid covers open upper lash seamlessly without touching bangs!
  using var coverPath = new GraphicsPath();
  var pts = eye.Aperture;
  var expPts = new F[pts.Length];
  for (int i = 0; i < pts.Length; i++) {
   float dx = pts[i].X - eye.Cx, dy = pts[i].Y - eye.Cy;
   expPts[i] = new F(eye.Cx + dx * 1.18f, eye.Cy + dy * (dy < 0 ? 1.38f : 1.08f));
  }
  coverPath.AddPolygon(expPts);

  // Fill descending warm-skin eyelid clipped to coverPath
  var skinClip = g.Save();
  g.SetClip(coverPath, CombineMode.Intersect);
  g.TranslateTransform(eye.Cx, eye.Cy);
  g.RotateTransform(eye.Angle);
  float coverH = (IsAir ? 102f : 92f) * k + (joy ? 8f : 14f) * k * k;
  float topY = IsAir ? -62f : -54f;
  var lidRect = new RectangleF(-95f, topY, 190f, Math.Max(4f, coverH));
  using var skinBrush = new LinearGradientBrush(
   new F(0, topY), new F(0, topY + 115f),
   Hex("FFF0EE"), Hex("FCDEDB")
  );
  g.FillRectangle(skinBrush, lidRect);
  g.Restore(skinClip);

  // Draw sleek, tapered dark-plum/indigo curved upper eyelash sweeping cleanly across the lid!
  g.TranslateTransform(eye.Cx, eye.Cy);
  g.RotateTransform(eye.Angle);
  float span = IsAir ? 64f : (isRight ? 58f : 63f);
  float yLid = (IsAir ? -36f : -28f) + (IsAir ? 62f : 52f) * k - (joy ? 14f * k : 0f);
  float bend = -12f + (joy ? -16f : 26f) * k;
  float thick = 8.5f + 4.5f * (1f - 0.35f * k);

  using var lash = new GraphicsPath();
  lash.AddBezier(-span, yLid, -span * 0.45f, yLid + bend, span * 0.45f, yLid + bend, span, yLid);
  lash.AddBezier(span, yLid, span * 0.48f, yLid + bend - thick, -span * 0.48f, yLid + bend - thick, -span, yLid);
  using var ink = new SolidBrush(Hex(IsGemini ? "452047" : "532544"));
  g.FillPath(ink, lash);

  // Subtle soft eyelid fold crease just above the lash for realistic anime depth!
  if (k > 0.25f) {
   using var crease = new Pen(Color.FromArgb((int)(110 * k), 178, 114, 134), 2.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
   float cyOff = yLid - thick - 9f;
   g.DrawBezier(crease, -span * 0.58f, cyOff + 4f, -span * 0.2f, cyOff + bend * 0.55f, span * 0.2f, cyOff + bend * 0.55f, span * 0.58f, cyOff + 4f);
  }
  g.Restore(lidState);
 }

 public unsafe void Render(Bitmap frame, in PoseParams p) {
  int w = frame.Width;
  using var rootMat = BuildRootMatrix(p, w);
  using var headMat = BuildHeadMatrix(p, rootMat);

  // 1. Clear canvas and draw Back Detached Rigid Parts (Wings, Ribbons, Tail, Air Legs, Cat/Elf Ears!)
  using (var g = Graphics.FromImage(frame)) {
   g.Clear(Color.Transparent);
   g.SmoothingMode = SmoothingMode.AntiAlias;
   g.InterpolationMode = InterpolationMode.HighQualityBicubic;
   foreach (var part in backParts) {
    var parentMat = part.Parent == "head" ? headMat : rootMat;
    DrawPart(g, part, parentMat, PartAngle(part.Name, p));
   }
  }

  // 2. Render Smooth Skeletal-Skinned Base (100% rigid head + continuous flowing hair/torso) composited OVER Back Parts!
  var data = frame.LockBits(new(0, 0, w, w), ImageLockMode.ReadWrite, PixelFormat.Format32bppPArgb);
  uint* dst = (uint*)data.Scan0;
  const int step = 6;
  float unit = 1470f / w;
  Span<F> lines = stackalloc F[2 * (w / step + 3)];
  int row = lines.Length / 2;

  for (int j = 0; j < w + step; j += step) {
   int cur = (j / step % 2) * row, prev = row - cur;
   for (int i = 0; i < w + step; i += step)
    lines[cur + i / step] = MapBaseToSource((i + 0.5f) * unit - 108f, (j + 0.5f) * unit - 172f, p);
   if (j == 0) continue;
   for (int i = 0; i < w; i += step) {
    int k = i / step;
    F a = lines[prev + k], b = lines[prev + k + 1], c = lines[cur + k], e = lines[cur + k + 1];
    for (int y = j - step; y < Math.Min(j, w); y++) {
     float v = (y - j + step) / (float)step;
     float x0 = a.X + (c.X - a.X) * v, y0 = a.Y + (c.Y - a.Y) * v;
     float sx = (b.X + (e.X - b.X) * v - x0) / step, sy = (b.Y + (e.Y - b.Y) * v - y0) / step;
     int rowOff = y * w;
     for (int x = i; x < Math.Min(i + step, w); x++, x0 += sx, y0 += sy) {
      if (x0 >= 0 && y0 >= 0 && x0 < BaseSize - 1 && y0 < BaseSize - 1) {
       int off = (int)y0 * BaseSize + (int)x0;
       uint fx = (uint)((x0 - (int)x0) * 256);
       uint fy = (uint)((y0 - (int)y0) * 256);
       uint color = Mix(
        Mix((uint)basePixels[off], (uint)basePixels[off + 1], fx),
        Mix((uint)basePixels[off + BaseSize], (uint)basePixels[off + BaseSize + 1], fx),
        fy);
       if ((color >> 24) >= 10) dst[rowOff + x] = BlendOver(dst[rowOff + x], color);
      }
     }
    }
   }
  }
  frame.UnlockBits(data);

  // 3. Draw Live2D Eyes (Clipped Moving Starry Irises + Eyelids + Blush + Mouth) & Front Detached Head Parts (Ahoge, Pendant)!
  using (var g = Graphics.FromImage(frame)) {
   g.SmoothingMode = SmoothingMode.AntiAlias;
   g.InterpolationMode = InterpolationMode.HighQualityBicubic;
   DrawLiveFace(g, p, headMat);
   foreach (var part in frontParts) {
    var parentMat = part.Parent == "head" ? headMat : rootMat;
    DrawPart(g, part, parentMat, PartAngle(part.Name, p));
   }
  }
 }
}
