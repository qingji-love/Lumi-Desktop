static class Check {
 public static void Run(){
  var life=new Life();var tests=new List<string>();
  void CheckState(bool ok,string name){tests.Add((ok?"PASS ":"FAIL ")+name);}
  void Wait(double seconds){for(int i=0;i<Math.Round(seconds*60);i++)life.Step(1.0/60);}
  Wait(59);CheckState(life.Sleep==0,"awake");
  Wait(16);CheckState(life.Sleep>.98&&life.Droplet>.95,"auto sleep");
  life.Grab();Wait(.39);CheckState(life.InAir&&life.CloseEyes>.97,"sleepy lift");
  Wait(.95);CheckState(life.CloseEyes>.96,"still sleepy at 1.34s");Wait(.64);CheckState(life.CloseEyes>.25&&life.CloseEyes<.77,"half awake");Wait(.46);CheckState(life.CloseEyes<.2,"opens eyes");
  for(int i=0;i<35;i++)life.Step(1.0/60,1);
  CheckState(life.Swing>.7,"momentum");
  life.Drop();Wait(.35);CheckState(life.InAir&&Math.Abs(life.Down-.25)<.03,"gravity");Wait(.43);CheckState(life.Land>.9&&!life.InAir,"land");
  Wait(.27);CheckState(life.Down<.91,"rebound");Wait(1.4);CheckState(Math.Abs(life.Swing)<.02&&life.Lift==0,"settle");
  life.Grab();Wait(.04);life.Drop();Wait(.3);CheckState(!life.dragging&&!life.InAir,"short grab");
  life.Nap();Wait(3);life.Pet();Wait(1);CheckState(life.Sleep<.03,"tap wake");
  for(int j=0;j<4;j++){life.Pet();Wait(.16);}CheckState(life.Pout>.5,"puff");
  life.Show();Wait(11.1);CheckState(!life.Showing&&!life.dragging&&life.Lift==0,"demo return");
  var rect=new Rectangle(-1600,0,1600,920);
  Point start=new(-280,680),cursor=new(-1000,500);
  foreach(var act in Enum.GetValues<Act>().Skip(1)){
   var a=new Adventure();a.Begin(act,rect,start,240,cursor);
   Point pos=start;bool safe=true;
   for(int i=0;i<1200&&a.Busy;i++){
    pos=a.Step(1.0/60,pos,240,rect,cursor,false);
    safe&=rect.Contains(new Rectangle(pos,new Size(240,240)));
   }
   CheckState(safe&&!a.Busy&&(!act.Equals(Act.Visit)||!new Rectangle(pos,new Size(240,240)).Contains(cursor)),act.ToString());
  }
  for(int trait=0;trait<3;trait++){
   var a=new Adventure{Trait=trait};bool safe=true;Point pos=start;int count=0;
   for(int i=0;i<6000;i++){
    Point m=new(-1100+(i/150)%2*110,360);
    bool prior=a.Busy;pos=a.Step(.04,pos,240,rect,m,true);
    if(!prior&&a.Busy)count++;
    if(trait==0&&pos!=start)safe=false;
   }
   CheckState(safe&&count>=3,"personality "+trait);
  }
  var stop=new Adventure();stop.Begin(Act.Walk,rect,start,240,cursor,false);
  stop.Step(.1,start,240,rect,new(-190,755),true);CheckState(!stop.Busy,"cursor avoidance");
  life.Nap();Wait(3);CheckState(!life.CanPlay,"manual nap blocks activities");
  File.WriteAllLines("checks.txt",tests);
 }
}




