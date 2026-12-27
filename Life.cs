using static System.Math;
sealed class Life {
 public readonly Adventure Fun = new();
 public double T, PatAge = 20, Sleep, Nod, Lift, Land, Swing, CloseEyes, Look, Pout, Droplet, Stretch;

 // Rich secondary spring physics, natural blinking, 2D gaze & lively micro-behaviors!
 public double GazeX, GazeY, Curiosity, Blink;
 public double HeadSpring, AhogeSpring, PendantSpring, SquashSpring;
 public double EarLDeg, EarRDeg, TailWag, StarGlint, Yawn;

 public double Burst => pickup >= 0 && dragging ? B((pickup - 2.20 * fromSleep - .22) / .2) : 0;
 public const double DemoHeight = .64;
 public double DemoRise => Showing ? S(demo, 4.4, 5.14) * (1 - Down) : 0;
 public bool AtRest => fall >= duration + .72;
 public double Down { get; private set; }
 public double HeightFactor { get; private set; }
 double duration, wakeDepth;
 static double Bounce(double t, double width) {
  double phase = Clamp(t / width, 0, 1);
  return 4 * phase * (1 - phase);
 }
 public bool InAir => Lift > .5;
 public int Delay = 60;
 public bool dragging, AutoSleep = true;
 public bool Showing => demo >= 0;
 public bool CanPlay => !manual && !Showing && Sleep < .01 && doze < 0 && PatAge > 3 && grump <= 0 && burst > 2 && (!AutoSleep || idle < Delay - 2);
 public bool Quiet => Sleep > .96 && !dragging && !Showing;
 double idle, doze = -1, pickup = -1, fall = -1, demo = -1, momentum, fromSleep, reach, grump, burst = 5, preNap;
 int taps;
 bool manual;

 // Secondary oscillator & micro-behavior state
 double headVel, ahogeVel, pendantVel, squashVel;
 double prevSwing, prevHeadTarget;
 double blinkClock = 2.4, blinkAge = 10, doubleBlinkGap = -1;
 double glanceClock = 3.2, wanderGazeX, wanderGazeY;
 double earFlickClock = 4.1, earFlickAge = 10;
 int earFlickSide = 1;
 double glintClock = 3.6, glintAge = 10;
 double prevLift;

 static double S(double x, double a, double b) => Motion.Ease((x - a) / (b - a));
 static double B(double x) => Exp(-x * x);
 static double NextRand(double lo, double hi) => lo + Random.Shared.NextDouble() * (hi - lo);

 public void Nap() { Reset(); doze = 0; manual = true; }
 public void Show() { Nap(); demo = 0; }
 void Reset() { if (dragging) Drop(); idle = 0; doze = demo = -1; manual = false; PatAge = 20; grump = 0; taps = 0; }
 public void Wake() {
  wakeDepth = Sleep;
  Reset();
  burst = 0;
  // Joyful little wake-up spring impulse on ahoge & ears
  ahogeVel += 120;
  squashVel -= 0.9;
  TriggerBlink(false);
 }
 public void Pet() {
  if (dragging) return;
  if (Sleep > .35) { Wake(); return; }
  if (PatAge > 1.2) taps = 0;
  idle = 0; demo = doze = -1; manual = false;
  if (++taps >= 4) {
   grump = 2.1; PatAge = 20; taps = 0;
   ahogeVel -= 180;
   squashVel += 1.4;
  } else if (grump <= 0 && PatAge > .48) {
   PatAge = 0;
   ahogeVel += 155;
   squashVel += 1.1;
   glintAge = 0;
  }
 }
 public void Grab() {
  demo = -1;
  Begin();
  ahogeVel -= 140;
  earFlickAge = 0;
 }
 void Begin() {
  fromSleep = Max(Sleep, Nod); preNap = CloseEyes; pickup = 0; fall = -1; Down = 0; dragging = true;
  doze = -1; manual = false; idle = 0; grump = 0; PatAge = 20; burst = 5;
 }
 public void Drop(double distance = DemoHeight) {
  if (!dragging) return;
  dragging = false; fall = 0; reach = Lift; idle = 0;
  Down = 0;
  duration = reach < .5 ? .08 : .38 + .32 * S(distance, 0, DemoHeight);
 }
 void TriggerBlink(bool allowDouble = true) {
  blinkAge = 0;
  doubleBlinkGap = allowDouble && Random.Shared.NextDouble() < 0.26 ? NextRand(0.24, 0.34) : -1;
 }

 public void Step(double dt, double horizontal = 0, double gaze = 0, bool near = false, bool rub = false, double gazeY = 0) {
  T += dt; PatAge += dt; burst += dt; idle += dt;
  if (demo >= 0) {
   demo += dt;
   if (demo >= 4.4 && demo < 8.65 && !dragging) Begin();
   if (demo >= 8.65 && dragging) Drop();
   if (dragging) horizontal = Cos((demo - 4.4) * 3.8) * .85;
   if (demo > 10.9) demo = -1;
  }
  if (near && !manual && !Showing && !dragging) {
   if (doze >= 0) Wake();
   idle = 0;
   // Playful ear perk & sparkle when user's cursor approaches!
   if (Curiosity < 0.25) {
    earFlickAge = 0;
    earFlickSide = gaze >= 0 ? 1 : -1;
    ahogeVel += 75 * (gaze >= 0 ? 1 : -1);
   }
  }
  if (rub && !dragging && Sleep < .15 && grump <= 0) { if (PatAge > 2) Pet(); else if (PatAge > 1.25) PatAge = 1.24; }
  if (!Fun.Busy && !dragging && AutoSleep && idle > Delay && doze < 0) doze = 0;
  Look += (gaze - Look) * (1 - Exp(-dt * 5.8));
  if (Fun.Busy) { doze = -1; idle = 0; }
  if (doze >= 0) doze += dt;
  double u = doze * (manual ? 1 : .19);
  Nod = .63 * B((u - .64) / .25) + .84 * B((u - 1.49) / .32);
  double target = S(u, 1.65, 2.55);
  Sleep += (target - Sleep) * (1 - Exp(-dt * (dragging ? 11 : 6)));
  grump = Max(0, grump - dt); Pout += (Min(1, grump * 3) - Pout) * (1 - Exp(-dt * 13));
  if (pickup >= 0) pickup += dt;
  if (fall >= 0) fall += dt;

  // Keep the limbs free until contact. Fall accelerates, then each rebound loses energy.
  double after = fall - duration;
  double progress = fall < 0 ? 0 : Clamp(fall / duration, 0, 1);
  double rebound = .135 * Bounce(after - .083, .38) + .032 * Bounce(after - .485, .20);
  Down = progress * progress - rebound;
  Lift = dragging ? S(pickup, 0, .24) : reach * S(after, .066, -.104);
  HeightFactor = dragging ? Lift : reach * (1 - progress * progress + rebound * 3);
  Land = fall >= 0 ? reach * (B((after - .082) / .096) - .29 * B((after - .275) / .115) + .25 * B((after - .47) / .061) + .08 * B((after - .69) / .058)) : 0;

  double aim = dragging ? Clamp(horizontal, -1, 1) : 0;
  for (double left = dt; left > 0; left -= .008) {
   double h = Min(left, .008);
   momentum += ((aim - Swing) * 99 - momentum * 11) * h;
   Swing += momentum * h;
  }
  Stretch = Sin(burst * PI / 1.9) * S(burst, 1.9, 1.35);
  CloseEyes = Max(Sleep, Max(Nod, Max(1.18 * Land, Max(wakeDepth * S(burst, 1.26, .4), .85 * B((burst - 1.45) / .14)))));
  if (fall >= 0) CloseEyes = Max(CloseEyes, S(after, -.17, -.025) * S(after, .46, .15));
  if (pickup >= 0 && pickup < 3.1) {
   double end = .18 + fromSleep * 1.34;
   CloseEyes = Max(CloseEyes, Max(preNap, S(pickup, 0, .08)) * S(pickup, end + .24 + .68 * fromSleep, end));
   if (fromSleep > .4) CloseEyes = Max(CloseEyes, .93 * B((pickup - 2.66) / .128));
  }
  CloseEyes = Clamp(CloseEyes, 0, 1);
  Droplet = S(Sleep, .67, .96) * (1 - S(pickup, 0, .09));
  if (pickup > 3.1 && !dragging) pickup = -1;

  // === Upgraded Natural Secondary Physics & Micro-Behaviors ===
  bool cursorActive = Abs(gaze) > 1e-4 || Abs(gazeY) > 1e-4;
  double curAim = cursorActive && !dragging && Sleep < 0.25 ? 1.0 : 0.0;
  Curiosity += (curAim - Curiosity) * (1 - Exp(-dt * (curAim > Curiosity ? 7.5 : 3.2)));

  // Natural idle gaze wandering (gentle curious micro-saccades when cursor is away!)
  glanceClock -= dt;
  if (glanceClock <= 0) {
   glanceClock = NextRand(2.4, 5.2);
   if (!cursorActive && Sleep < 0.2 && !dragging) {
    bool recenter = Random.Shared.NextDouble() < 0.42;
    double nx = recenter ? 0 : NextRand(-0.62, 0.62);
    double ny = recenter ? 0 : NextRand(-0.34, 0.26);
    if (Abs(nx - wanderGazeX) > 0.45 && blinkAge > 0.5) TriggerBlink(false);
    wanderGazeX = nx; wanderGazeY = ny;
   }
  }
  double targetGX = cursorActive ? Clamp(gaze * 1.35, -1, 1) : (dragging ? Clamp(Swing * 0.9, -1, 1) : wanderGazeX * (1 - Sleep));
  double targetGY = cursorActive ? Clamp(gazeY * 1.15, -0.85, 0.85) : (dragging ? -0.22 : wanderGazeY * (1 - Sleep));
  if (Pout > 0.2) { targetGX = -0.58; targetGY = -0.15; }
  GazeX += (targetGX - GazeX) * (1 - Exp(-dt * 11.5));
  GazeY += (targetGY - GazeY) * (1 - Exp(-dt * 10.5));

  // Organic asymmetric natural blinking (fast 65ms close, smooth 155ms open + occasional double-blink!)
  blinkClock -= dt;
  blinkAge += dt;
  if (doubleBlinkGap > 0) {
   doubleBlinkGap -= dt;
   if (doubleBlinkGap <= 0) { blinkAge = 0; doubleBlinkGap = -1; }
  } else if (blinkClock <= 0 && Sleep < 0.3 && !Fun.Busy) {
   blinkClock = NextRand(2.5, 5.4);
   TriggerBlink(true);
  }
  double bioBlink = blinkAge < 0.068 ? S(blinkAge, 0, 0.068) : S(blinkAge, 0.23, 0.078);
  Blink = Clamp(Max(bioBlink, Max(CloseEyes, Fun.Mode == Act.Stretch ? Fun.Blend * 0.75 : 0)), 0, 1);

  // Subtle sleepy yawn during waking stretch or pre-nap nod
  Yawn = Clamp(Max(B((burst - 0.55) / 0.28) * wakeDepth * 0.85, B((Nod - 0.72) / 0.18) * 0.55), 0, 1);

  // Secondary spring-damper oscillators (fixed substeps for 100% numerical stability!)
  double swingAccel = (Swing - prevSwing) / Max(0.004, dt);
  prevSwing = Swing;
  double liftVel = (Lift - prevLift) / Max(0.004, dt);
  prevLift = Lift;

  double petWave = S(PatAge, 0, .24) * S(PatAge, 2.35, 1.2);
  double targetHeadDeg =
   0.7 * Sin(1.24 * T) + 0.35 * Sin(2.15 * T + 0.9)
   + 6.2 * petWave * Cos((PatAge - 0.5) * 6.0)
   + 5.2 * Sleep + 3.6 * Nod
   - 3.4 * Look * (0.65 + 0.35 * Curiosity)
   + 5.0 * Pout
   + 6.5 * Swing * Lift;
  double headAccel = (targetHeadDeg - prevHeadTarget) / Max(0.004, dt);
  prevHeadTarget = targetHeadDeg;

  double targetPendant = -HeadSpring * 0.82 - Swing * 13.5 * (0.35 + 0.65 * Lift);
  double targetAhoge = -headAccel * 0.24 - swingAccel * 1.4 - liftVel * 6.5
   + 3.5 * Sin(1.9 * T) + 14.0 * petWave * Sin(9.0 * PatAge - 0.6) - 8.0 * Sleep;
  double targetSquash = Land * 0.115 + Sleep * 0.042 + Nod * 0.032 - Stretch * 0.048 - Lift * 0.015
   + (Fun.Busy && Fun.Time < 0.22 ? 0.055 * Sin(Fun.Time / 0.22 * PI) : 0);

  for (double rem = dt; rem > 0; rem -= 0.008) {
   double h = Min(rem, 0.008);
   // Head follow-through spring
   headVel += ((targetHeadDeg - HeadSpring) * 85 - headVel * 12.5) * h;
   HeadSpring += headVel * h;
   // Ahoge lively underdamped spring!
   ahogeVel += ((targetAhoge - AhogeSpring) * 145 - ahogeVel * 7.8) * h;
   AhogeSpring = Clamp(AhogeSpring + ahogeVel * h, -26, 26);
   // Gravity pendulum for tassel / Gemini star charms!
   pendantVel += ((targetPendant - PendantSpring) * 68 - pendantVel * 5.2) * h;
   PendantSpring = Clamp(PendantSpring + pendantVel * h, -22, 22);
   // Elastic landing & anticipation squash spring
   squashVel += ((targetSquash - SquashSpring) * 165 - squashVel * 14.5) * h;
   SquashSpring = Clamp(SquashSpring + squashVel * h, -0.10, 0.16);
  }

  // Independent lively Left/Right Ear dynamics (cat-ear flicks, perk on hover, 飞机耳 on pout/grab, sleepy droop!)
  earFlickClock -= dt;
  earFlickAge += dt;
  if (earFlickClock <= 0 && Sleep < 0.4) {
   earFlickClock = NextRand(3.0, 7.2);
   earFlickAge = 0;
   earFlickSide = Random.Shared.NextDouble() < 0.5 ? -1 : 1;
  }
  double flickPulse = earFlickAge < 0.28 ? (-13.5 * B((earFlickAge - 0.075) / 0.042) + 5.5 * B((earFlickAge - 0.175) / 0.055)) : 0;
  double baseEar =
   1.4 * Sin(1.6 * T)
   + 7.5 * Curiosity
   + 8.5 * petWave * (0.6 + 0.4 * Sin(11 * PatAge))
   - 21.5 * Pout                 // Adorable 飞机耳 (airplane ears) on 4-tap pout!
   - 13.0 * Sleep - 7.0 * Nod    // Sleepy relaxed droop
   - 14.5 * Burst                // Startled ear flatten when picked up!
   + 6.5 * Stretch;
  EarLDeg = Clamp(baseEar + (earFlickSide < 0 ? flickPulse : 0), -25, 16);
  EarRDeg = Clamp(-(baseEar + (earFlickSide > 0 ? flickPulse : 0)), -16, 25);

  // Tail wag & Gemini hairpin periodic prism glint!
  TailWag = Sin(1.45 * T) + petWave * (1.8 * Sin(9.5 * PatAge)) + Curiosity * 0.45 * Sin(4.8 * T);
  glintClock -= dt;
  glintAge += dt;
  if (glintClock <= 0) {
   glintClock = NextRand(3.8, 7.4);
   glintAge = 0;
  }
  StarGlint = glintAge < 0.58 ? Sin(glintAge / 0.58 * PI) : 0;
  if (petWave > 0.2) StarGlint = Max(StarGlint, 0.55 + 0.45 * Sin(PatAge * 10));
 }
}
