using static System.Math;
using F = System.Drawing.PointF;

sealed partial class Motion {
 // Key poses share an origin at the seated feet. Negative offsets are inverse sample positions.
 struct Pose {
  public double nod, tilt, handX, handY, wing, hair, chew, focus, eyes, body, squash, earBounce;
  public int key;
 }
 Pose actor;
 static double Hold(double t, double enter, double ready, double leave, double end) => S(t, enter, ready) * S(t, end, leave);
 static double Accent(double t, double peak, double width) => Bell((t - peak) / width);

 void Direct(Adventure a, int key, bool isGemini) {
  double t = a.Time;
  actor = new Pose { key = key };
  ref Pose v = ref actor;
  // Multi-harmonic organic seated breathing + gentle pose-change anticipation accent!
  v.body = 1.9 * Sin(t * 1.72 - .85) + 0.45 * Sin(t * 3.44 - .3);
  v.nod = -5.5 * Accent(t, .20, .11) - 4.5 * Accent(a.Duration - t, .20, .11) + 2.4 * a.CellAccent;
  v.squash = 0.018 * a.CellAccent;
  v.earBounce = 3.2 * a.CellAccent + 1.4 * Sin(t * 2.4);

  switch (a.Mode) {
   case Act.Read:
    // Lumi: moon story book; Gemini-chan: holographic star-chart terminal!
    double line = Hold(t, .53, 1.31, 1.49, 1.64) + Hold(t, 1.68, 2.11, 2.24, 2.46) + Hold(t, 2.95, 3.77, 4.04, 4.33);
    v.focus = 6.5 * line - 3.2;
    v.eyes = 5.5 * line - 2.2;
    v.tilt = .028 * line - .042 * Hold(t, 3.76, 4.29, 4.88, 5.44) + .018 * Sin(t * 1.4);
    v.nod += -6 * Accent(t, 2.2, .2) + 12 * Accent(t, 4.25, .13) + 4.5 * Hold(t, 4.32, 4.5, 4.92, 5.3);
    v.handY = key == 5 ? 9 * Cos((t - 2.25) * 6.4) : key == 6 ? -11 * Accent(t, 4.25, .16) : key == 7 ? -9 * Accent(t, 5.45, .14) : 5 * Accent(t, 2.26, .22);
    v.handX = key == 5 ? 8 * Cos((t - 2.25) * 7.2) : 0;
    v.body += 5.5 * Accent(t, 5.7, .10) + 4.5 * Accent(t, 6.02, .10) + 2.5 * Accent(t, 6.36, .11);
    v.earBounce += key == 6 ? 7.5 * Accent(t, 4.32, .24) : 0;
    break;

   case Act.Cake:
    // Gemini-chan's bespoke Galaxy Star Macaron choreography (cells 8 -> 9 -> 10 -> 11)
    double lift = Hold(t, 1.05, 1.55, 2.15, 2.65);
    v.handY = key == 8 ? 34 * lift : key == 9 ? -10 * (1 - lift) + 5 * Sin((t - 1.55) * 8.5) : key == 10 ? 18 * (1 - S(t, 2.55, 3.05)) : 3 * Sin(t * 3.2);
    v.nod += -6.5 * Hold(t, .45, .95, 1.35, 1.65) - 7.5 * Accent(t, 1.95, .15) + 6 * Accent(t, 2.52, .20);
    v.chew = key == 10 ? (Accent(t, 2.95, .13) + .90 * Accent(t, 3.38, .13) + .75 * Accent(t, 3.85, .15)) : 0;
    v.nod -= 4.2 * v.chew;
    v.focus = key == 10 ? 4 * S(t, 3.35, 3.65) : 0;
    v.tilt = -.044 * Hold(t, 4.25, 4.75, 5.55, 6.05) + .024 * Sin(t * 2.1);
    v.wing = 13 * Accent(t, 4.55, .18) + 7 * Accent(t, 4.95, .18);
    v.body += key == 11 ? 4.5 * Sin((t - 4.35) * 4.5) : 0;
    v.earBounce += key == 9 ? 6.5 * Accent(t, 1.85, .25) : key == 11 ? 5.5 * Sin((t - 4.35) * 5.2) : 0;
    break;

   case Act.Tail:
    double poke = Accent(t, 1.05, .17) + 1.45 * Accent(t, 2.12, .15);
    v.tilt = .048 * Hold(t, .30, .90, 1.45, 1.82) - .044 * Hold(t, 2.18, 2.62, 3.30, 3.72);
    v.handY = -10 * poke;
    v.handX = -10 * poke;
    v.nod += -5.5 * poke + 8.5 * Accent(t, 2.34, .18);
    v.wing = 11 * Accent(t, 2.42, .17);
    v.earBounce += 6.5 * poke + 4.5 * Accent(t, 2.38, .22);
    break;

   case Act.Stretch:
    double rub = Hold(t, .28, .49, 1.12, 1.42) * Sin((t - .3) * 12.5);
    double inhale = Hold(t, 1.45, 2.12, 2.68, 3.45);
    v.handX = key == 14 ? 5.5 * rub : 9.5 * (1 - inhale);
    v.handY = key == 14 ? 7.5 * rub : -22 * (1 - inhale);
    v.nod += -8.5 * Accent(t, 1.38, .26) + 5.5 * inhale;
    v.tilt = .038 * rub - .022 * inhale * Sin(t * 3.1);
    v.body += 14 * inhale - 6.5 * Accent(t, 3.38, .15);
    v.wing = 14 * Hold(t, 1.65, 2.32, 2.75, 3.40);
    v.squash = -0.048 * inhale + 0.042 * Accent(t, 3.40, .14);
    v.earBounce += key == 15 ? 9.0 * inhale : -3.0;
    break;
  }
  v.hair = 1.9 * Sin(t * 1.75 - 1.35) + .26 * v.wing;
 }

 F Seated(double x, double y, bool isGemini) {
  ref Pose v = ref actor;
  double cx = isGemini ? 313 : 321;
  double ax = Abs(x - cx);
  double head = S(y, 338, 282) * S(ax, 232, 156);
  double neckX = x - (isGemini ? 316 : 332), neckY = y - 314;
  double co = Cos(v.tilt), si = Sin(v.tilt);
  double dx = head * (neckX * (co - 1) - neckY * si - v.focus);
  double dy = head * (neckX * si + neckY * (co - 1) + v.nod);

  // Subtle eye reading scan inside lenses
  if (!isGemini) {
   dx -= v.eyes * (Bell((x - 287) / 18) * Bell((y - 282) / 12) + Bell((x - 374) / 18) * Bell((y - 260) / 12));
  } else if (v.key == 4 || v.key == 6) {
   dx -= v.eyes * (Bell((x - 275) / 18) * Bell((y - 252) / 14) + Bell((x - 365) / 18) * Bell((y - 246) / 14));
  }

  // Elastic vertical stretch/squash anchored at seated shoes (y = 608)
  if (Abs(v.squash) > 1e-4) {
   y = 608 + (y - 608) * (1 + v.squash);
   x = cx + (x - cx) * (1 - v.squash * 0.35);
  }
  dy += v.body * S(y, 492, 326);

  double prop = 0;
  if (v.key <= 7) {
   prop = S(y, 304, 346) * S(y, 501, 437) * S(Abs(x - (isGemini ? 315 : 334)), 194, 112);
   if (!isGemini && (v.key == 4 || v.key == 5)) {
    double arm = Bell((x - 241) / 40) * Bell((y - 375) / 76);
    double reach = Hold(life.Fun.Time, 1.99, 2.42, 2.51, 2.95);
    dy += arm * (v.key == 4 ? 33 * reach : -31 * (1 - reach));
    dx += arm * reach * 8;
   }
  } else if (v.key <= 11) {
   prop = S(y, 325, 398) * S(y, 512, 419) * S(Abs(x - (isGemini ? 316 : 339)), 156, 82);
   if (v.key == 9) prop = S(y, 268, 330) * S(y, 445, 385) * S(Abs(x - 316), 138, 68);
   // Cute puffed-cheek chew wobble!
   dx -= Sign(x - (isGemini ? 316 : 338)) * v.chew * 4.5 * Bell((y - 295) / 22) * Bell((Abs(x - (isGemini ? 316 : 338)) - 52) / 24);
  } else if (v.key <= 13) {
   prop = Bell((x - (v.key == 12 ? 255 : 275)) / 52) * Bell((y - 338) / 46);
  } else if (v.key == 14) {
   prop = Bell((x - (isGemini ? 265 : 285)) / 42) * Bell((y - 275) / 48);
  } else {
   prop = S(ax, 105, 177) * S(y, 381, 231);
   dx += Sign(x - cx) * v.handX * prop;
  }

  if (v.key != 15) dx -= v.handX * prop;
  dy += v.handY * prop;

  if (!isGemini) {
   dy += S(ax, 159, 254) * S(y, 250, 335) * S(y, 463, 391) * v.wing;
  } else {
   // Cat ears lively perk/bounce & fluffy tail/hair flow on Gemini-chan's seated acts!
   double earMask = S(y, 175, 78) * S(ax, 42, 115) * S(ax, 225, 155);
   dy -= earMask * v.earBounce * 0.9;
   dx += earMask * Sign(x - cx) * v.earBounce * 0.35;
   double tailMask = Bell((x - 165) / 92) * Bell((y - 455) / 96);
   dy += tailMask * (4.5 * Sin(life.Fun.Time * 3.1) + v.wing * 0.65);
  }
  // Flowing lower curly hair & ahoge sway!
  dx += S(y, 100, 29) * v.hair * 1.45;
  dx += S(ax, 145, 255) * S(y, 310, 485) * 4.2 * Sin(life.Fun.Time * 2.1 - y * 0.008);

  return new F((float)((x + dx) * N / 627 - .5), (float)((y + dy) * N / 627 - .5));
 }
}
