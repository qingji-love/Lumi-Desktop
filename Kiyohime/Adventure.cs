using static System.Math;
enum Act { Rest, Read, Cake, Walk, Fly, Tail, Stretch, Peek, Visit }
sealed class Adventure {
 public static readonly string[] Titles = { "休息一下", "读月亮故事书", "草莓小蛋糕", "沿任务栏散步", "扑扇翅膀飞一圈", "逗逗尾巴", "伸个懒腰", "躲到边边探头", "来我旁边" };
 public static readonly string[] GeminiTitles = { "休息一下", "推演星轨全息屏", "啃星空马卡龙", "猫步巡逻任务栏", "星辉御空浮游", "逗逗大猫尾", "大猫猫伸懒腰", "竖耳暗中观察", "星辉闪现贴贴" };
 public static string[] TitlesFor(int character) => character == 1 ? GeminiTitles : Titles;
 public static readonly string[] Traits = { "乖巧型", "活泼型", "黏人型" };
 public static readonly string[] Characters = { "小龙娘 · Lumi", "哈基米 · Gemini娘" };

 public Act Mode { get; private set; }
 static readonly Act[][] Pools = {
  new[]{ Act.Read, Act.Read, Act.Cake, Act.Stretch, Act.Tail },
  new[]{ Act.Walk, Act.Fly, Act.Read, Act.Cake, Act.Tail, Act.Stretch, Act.Peek },
  new[]{ Act.Visit, Act.Visit, Act.Visit, Act.Tail, Act.Cake, Act.Read }
 };
 public static bool Available(int trait, Act mode) => Pools[trait].Contains(mode);
 public int Trait, Character, Allowed = 510;
 public bool UseLumiCake = true;
 public double Time, Duration, Phase, Blend;
 public bool Right, Manual;
 public bool Busy => Mode != Act.Rest;
 public bool Air => Mode is Act.Fly or Act.Visit;
 public bool Moves => Air || Mode is Act.Walk or Act.Peek;
 public bool Descending => Mode == Act.Walk && Time < Duration - 3.7;

 // Smooth keyframe-to-keyframe crossfade tracking (eliminates every 1-frame snap!)
 public int PrevCell { get; private set; } = -1;
 public double CellBlend { get; private set; } = 1.0;
 public double CellAccent { get; private set; }
 int trackedCell = -1;
 double cellAge = 10;

 public int Cell => Descending ? 3 : Mode switch {
  Act.Read => Time < 2.25 ? 4 : Time < 2.71 ? 5 : Time < 4.16 ? 4 : Time < 5.34 ? 6 : Time < 7.24 ? 7 : 4,
  Act.Cake => Time < 1.55 ? 8 : Time < 2.55 ? 9 : Time < 4.35 ? 10 : 11,
  Act.Tail => Time < 2.18 ? 12 : 13,
  Act.Stretch => Time < 1.63 ? 14 : 15,
  Act.Walk => 2,
  Act.Fly or Act.Visit => 3,
  _ => -1
 };

 public int Side;
 public double PeekOffset;
 public double HalfStep => Abs(end.X - start.X) * 735.0 / (16 * size);
 double until = 27, still;
 Point start, end, mouse;
 Rectangle area;
 int size, edge;
 Act last;

 double approachEdge;
 public bool EdgeGame=>Mode==Act.Peek&&approachEdge>0;
 public bool GoingToEdge=>EdgeGame&&Time<approachEdge;
 public void ApproachEdge(){
  approachEdge=Clamp(Abs(edge-start.X)/(size*.95),.65,5);
  Duration=approachEdge+9;
  Right=Side>0;
 }
 public void Stop() {
  approachEdge=0;
  if (Busy) last = Mode;
  Mode = Act.Rest;
  Time = Blend = PeekOffset = CellAccent = 0;
  PrevCell = trackedCell = -1;
  CellBlend = 1.0;
  cellAge = 10;
  until = Trait == 0 ? Random.Shared.Next(39, 57) : Random.Shared.Next(16, 30);
 }

 public void Begin(Act mode, Rectangle bounds, Point pos, int width, Point cursor, bool manual = true) {
  Stop(); if (mode == Act.Rest) return;
  Mode = mode; Manual = manual; start = pos; end = pos; size = width; area = bounds;
  int x0 = area.Left, x1 = Max(x0, area.Right - width), floor = Max(area.Top, area.Bottom - width);
  Side = pos.X < (x0 + x1) / 2 ? -1 : 1; Right = Side == -1; edge = Side < 0 ? x0 : x1;
  Duration = mode switch {
   Act.Read => 8.35,
   Act.Cake => Character == 1 || !UseLumiCake ? 6.20 : (double)CakeCel.Count / CakeCel.Fps,
   Act.Stretch => 3.65,
   Act.Tail => 3.85,
   Act.Peek => 5.8,
   _ => 4.5
  };
  if (mode == Act.Walk || mode == Act.Fly)
   end = new(Clamp(pos.X - Side * (int)(size * (Air ? 2.3 : 1.65)), x0, x1), mode == Act.Walk ? floor : Clamp(pos.Y, area.Top, floor));
  if (mode == Act.Visit) {
   int beside = cursor.X + 38 + size <= area.Right ? cursor.X + 38 : cursor.X - size - 38;
   end = new(Clamp(beside, x0, x1), Clamp(cursor.Y - size / 2, area.Top, floor)); Right = end.X > pos.X;
   Duration = Clamp(PointDistance(start, end) / size * .84, 1.8, 5);
  }
  if (mode == Act.Walk) Duration = 3.7 + Abs(pos.Y - floor) / (double)size * .86;
  trackedCell = Cell;
  PrevCell = -1;
  CellBlend = 1.0;
  cellAge = 10;
 }

 public void WalkTowards(Point cursor){
  if(Mode!=Act.Walk||!area.Contains(cursor))return;
  int goal=cursor.X>start.X+size/2?cursor.X-size-34:cursor.X+34;
  int x=Clamp(goal,area.Left,Max(area.Left,area.Right-size));
  if(Abs(x-start.X)<size*.4)return;
  end.X=start.X+Clamp(x-start.X,-2*size,2*size);
  Right=end.X>start.X;
 }
 static double PointDistance(Point a, Point b) => Sqrt(Pow(a.X - b.X, 2) + Pow(a.Y - b.Y, 2));
 static double E(double x) => Motion.Ease(x);

 public Point Step(double dt, Point pos, int width, Rectangle screen, Point cursor, bool allowed) {
  if (PointDistance(cursor, mouse) > 8) { mouse = cursor; still = 0; } else still += dt;
  if (!Busy) {
   if (!allowed || still > 55) return pos;
   until -= dt; if (until > 0) return pos;
   if (new Rectangle(pos, new Size(width, width)).Contains(cursor)) { until = 4; return pos; }
   var actions = Pools[Trait];
   var opts = actions.Where(a => (Allowed & (1 << (int)a)) != 0
     && (a != Act.Peek || Min(pos.X - screen.Left, screen.Right - pos.X - width) < width * .8)
     && (a != Act.Visit || screen.Contains(cursor) && still > 1 && PointDistance(cursor, new Point(pos.X + width / 2, pos.Y + width / 2)) > width * 1.35)).ToArray();
   if (opts.Any(a => a != last)) opts = opts.Where(a => a != last).ToArray();
   if (opts.Length == 0) { until = 3; return pos; }
   Begin(opts[Random.Shared.Next(opts.Length)], screen, pos, width, cursor, false);
  }
  Time += dt;
  int curCell = Cell;
  if (curCell != trackedCell) {
   PrevCell = trackedCell;
   trackedCell = curCell;
   cellAge = 0;
  } else {
   cellAge += dt;
  }
  CellBlend = PrevCell >= 0 ? E(cellAge / 0.19) : 1.0;
  if (CellBlend >= 0.999) PrevCell = -1;
  CellAccent = Exp(-Pow((cellAge - 0.085) / 0.095, 2));

  double u = Min(1, Time / Duration);
  Blend = E(Time / .34) * E((Duration - Time) / .36);
  double k = E(u), x = start.X, y = start.Y;
  if (Mode == Act.Walk) {
   double approach = Duration - 3.7;
   y += (end.Y - start.Y) * E(Time / Max(.001, approach));
   double progress = Clamp((Time - approach) / 3.7, 0, 1);
   k = progress - Sin(2 * PI * progress) * .24 / (2 * PI);
   x += (end.X - start.X) * k;
   Phase = (end.X == start.X ? k : Abs((Round(x) - start.X) / (end.X - start.X))) * PI * 8;
  } else if (Air) {
   x += (end.X - start.X) * k;
   // Graceful curved arc with gentle figure-8 hover float!
   double arc = Min(size * .89, start.Y - area.Top) * Pow(Sin(PI * u), 2);
   y += (end.Y - start.Y) * k - arc;
  } else if (Mode == Act.Peek) {
   if(EdgeGame){
    x+=(edge-start.X)*E(Time/approachEdge);
    Right=GoingToEdge?Side>0:Side<0;
    double t=Time-approachEdge;
    PeekOffset=Side*(.48-.14*E((t-1)/.7))*E((t+.35)/.7)*E((Duration-Time)/.65);
   }else{
   double hide = E(u * 3.4) * E((1 - u) * 4);
   x += (edge - start.X) * hide;
   PeekOffset = Side * (.55 - .21 * E((u - .39) / .08) * E((.70 - u) / .11)) * hide;
  }
   }
  Point next = new((int)Round(x), (int)Round(y));
  if (!Manual && Moves && !EdgeGame && new Rectangle(next.X - 16, next.Y - 16, size + 32, size + 32).Contains(cursor)) {
   Stop(); return pos;
  }
  if (u >= 1) Stop();
  return next;
 }
}
