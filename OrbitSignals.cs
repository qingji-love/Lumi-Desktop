using W=System.Windows;
using M=System.Windows.Media;
using static System.Math;
using static SectorArt;

sealed partial class SiderealDial {
    // Stylised coastlines in the 1200 x 700 dial plane.
    static M.ImageSource Atlas()=>Draw(1200,700,d=>{
        var coast=M.Geometry.Parse("""
        M44 186 L72 150 118 148 150 133 214 155 249 137 287 160 341 147 324 176 295 194 318 218 340 192 371 216 385 241 353 249 321 283 304 320 291 296 256 310 251 338 302 361 314 378 276 363 239 345 215 304 190 293 163 243 138 211 108 198 62 218 89 188 Z
        M246 127 L267 112 314 114 334 140 286 134 Z M345 120 L423 91 491 105 456 137 446 173 394 200 382 159 Z
        M302 379 L327 359 374 368 403 392 454 410 438 453 416 462 393 504 366 528 350 568 364 591 340 580 333 535 340 471 307 445 289 410 Z
        M494 252 L500 228 517 244 506 256 Z M483 245 L490 238 491 254 478 257 Z
        M504 286 L507 266 535 263 542 244 573 236 561 222 550 226 535 213 570 175 604 161 634 175 610 186 650 202 688 165 735 162 762 136 841 131 856 152 918 142 957 160 1037 155 1123 181 1150 205 1103 198 1060 217 1044 251 1032 222 988 238 965 271 987 304 972 319 953 286 927 326 894 337 914 374 889 390 857 346 822 357 801 397 780 366 769 332 734 324 698 354 672 307 626 289 605 300 579 265 583 292 558 270 536 271 526 292 Z
        M500 305 L540 288 583 304 621 301 654 366 692 359 655 402 648 444 611 494 580 491 561 435 564 393 548 378 490 371 470 347 Z
        M680 432 L671 475 656 462 Z M1024 268 L1015 305 994 318 1010 300 Z
        M851 388 L902 425 889 430 Z M917 402 L949 384 955 416 931 427 Z M980 422 L1032 431 1043 453 1004 439 Z
        M934 483 L972 467 1002 443 1024 461 1043 442 1073 489 1051 535 1020 533 995 512 931 527 Z M1115 519 L1122 535 1096 559 1090 553 Z
        """);
        d.DrawGeometry(Ink("#127DC4FF"),Pen("#618CCAFB",.85),coast);
        d.PushClip(coast);
        var dust=Ink("#8FD0EFFF");
        for(int y=90;y<600;y+=6)
            for(int x=40;x<1160;x+=6)d.DrawEllipse(dust,null,new(x,y),.86,.86);
        var grid=Pen("#4390C8EF",.65);
        for(int i=0;i<32;i++)d.DrawLine(grid,new(30+i*36,90),new(30+i*36,600));
        for(int i=0;i<15;i++)d.DrawLine(grid,new(30,90+i*36),new(1160,90+i*36));
        d.Pop();
        W.Point[] nodes=[new(173,245),new(306,276),new(356,414),new(526,253),new(595,344),new(760,235),new(898,308),new(1007,491)];
        foreach(var (a,b) in new[]{(0,1),(1,2),(1,3),(3,4),(3,5),(5,6),(6,7)}){
            var start=nodes[a];var end=nodes[b];
            var arc=new M.StreamGeometry();
            using(var c=arc.Open()){
                c.BeginFigure(start,false,false);
                c.QuadraticBezierTo(new((start.X+end.X)/2+22,Min(start.Y,end.Y)-53),end,true,false);
            }
            d.DrawGeometry(null,new M.Pen(dust,.85){DashStyle=new M.DashStyle([2,5],0)},arc);
        }
        foreach(var p in nodes){Glow(d,p,14,"#9181DDFF");d.DrawEllipse(dust,null,p,2,2);}
    });
    // Rasterize the dotted coastline once, then animate only its opacity.
    static readonly Lazy<M.ImageSource> atlas=new(()=>{
        var visual=new M.DrawingVisual();
        using(var dc=visual.RenderOpen())dc.DrawImage(Atlas(),new(0,0,1800,1050));
        var bitmap=new M.Imaging.RenderTargetBitmap(1800,1050,96,96,M.PixelFormats.Pbgra32);
        bitmap.Render(visual);bitmap.Freeze();return bitmap;
    });
    static readonly Lazy<M.FormattedText[]> digits=new(()=>new[]{Glyph("0",12,"#ABE0FF"),Glyph("1",12,"#D2F4FF")});
    void DrawSignals(M.DrawingContext d){
        d.PushOpacity(.19+.28*Pow(.5+.5*Sin(seconds*.75),2));
        d.DrawImage(atlas.Value,new(0,0,1200,700));d.Pop();
        if(seconds<=0)return;
        for(int i=0;i<4;i++){
            double cycle=seconds/(3.8+i*.49)+i*.25;
            double u=cycle%1;
            double startX=(i%2==0?480:1170)+105*Sin(Floor(cycle)*2.3+i);
            double startY=(i<2?35:340)+28*Cos(Floor(cycle)+i);
            double x=startX-540*u,y=startY+312*u;
            double alpha=Clamp(Min(u*7,(1-u)*6),0,1);
            d.PushOpacity(alpha*(i%2==0?.78:.64));
            d.PushTransform(new M.TranslateTransform(x,y));
            d.PushTransform(new M.RotateTransform(-30));
            for(int j=0;j<27;j++){
                double v=j/27d;
                double a=(1-v)*(1-v*.7);
                int bit=(int)((j*13+j*j*7+Floor(seconds*9+i*17+j*.32))%17)%2;
                d.PushOpacity(a);
                d.DrawText(digits.Value[bit],new(9+j*8, -7+1.5*Sin(j*.36+seconds*3)));
                d.Pop();
            }
            Glow(d,new(0,0),24,"#B85DC6FF");
            Glow(d,new(11,0),44,"#839DDFFF",.045);
            d.DrawEllipse(Ink("#EDF8FFFF"),null,new(0,0),2.1,1.7);
            d.Pop();d.Pop();d.Pop();
        }
    }
}
