// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Lumi Desktop contributors
// In-memory style contract. For theme.json field names see the v1 creator guide.
using System;
using System.IO;
using System.Linq;

public sealed record ThemeStyle {
 public const string DefaultScript="""
从者，清姬。别看我这样，我可是Berserker哦。请务必多关照哦，御主大人。
呼，终于能喘口气了呢。
真讨厌……胃里又开始发烫了……简直就像是快要吐火似的。
似乎又向龙接近了一些。
看样子，我是龙呢。
御主，恳求您务必不要向现在的我说谎哦。会让我想吃了您的啊，呵呵呵。
哎呀，怎么了？逆鳞可不是用来触摸的哦？
真是个让人为难的人呢，就那么想被烧吗？
呵呵，我快要认真了哦？
真是的……真是个让人为难的人啊……
请触摸我吧。不要撒谎，触碰您想触碰的位置。这就是我的愿望。
我们之间结下了紧密的牵绊。这都是由于我与御主的爱吧。然后还剩，没错，戒指、彩礼、婚纱……呵呵，呵呵呵，呵呵呵。
旅行是件好事哦。不妨尝试一下吧？
是的，我会对御主尽忠尽责。前提是，只要您不对我撒谎。
很不好意思的是，我一直被娇生惯养，因此对主人这个概念十分淡漠。
诚实。这词汇是多么的美妙啊。我相信这是人类创造的最完美的词汇。
谎言。多么令人厌恶的词汇啊。最为糟糕的词汇，是我最讨厌的东西。
您难道不认为没有谎言的世界十分美妙吗？不知道圣杯是否能够实现……
好像发生了什么呢，去确认一下吧？
大人您的生日吗？呵呵，真是值得庆贺呢。
""";
 string seaScript="";
 public string SeaScript{
  get=>seaScript;
  init{
   // Older packs have a seventh bond line in slot 11.
   var rows=value?.Replace("\r\n","\n").Split('\n');
   seaScript=rows?.Length==21?string.Join("\n",rows.Where((_,i)=>i!=10)):value;
  }
 }
 public int Version{get;init;}=1;
 public string Accent{get;init;}="#8ECBFF";
 public double OrbitSpeed{get;init;}=3.3;
 public double Veil{get;init;}=.32;
 public string Menu{get;init;}="";
 public string Work{get;init;}="";
 public string Detail{get;init;}="";
 public string Chat{get;init;}="";
 public string Tint{get;init;}="#101D35";
 public string Ink{get;init;}="#EAF4FF";
 public string Font{get;init;}="Microsoft YaHei UI";
 public int Size{get;init;}=14;
 public int Round{get;init;}=21;
 public double Glass{get;init;}=.94;
 public bool Motion{get;init;}=true;
 public bool Valid()=>SeaScript!=null&&(SeaScript==""||SeaScript.Split('\n') is {Length:20} rows&&rows.All(row=>!string.IsNullOrWhiteSpace(row)&&row.Length<=64&&!row.Any(char.IsControl)))&&Size is >=12 and <=17&&Round is >=0 and <=30&&Glass is >=.8 and <=1&&
  Font is "Microsoft YaHei UI" or "SimSun" or "SimHei" or "KaiTi"&&
  new[]{Tint,Ink}.All(c=>c is {Length:7}&&c[0]=='#'&&c.Skip(1).All(Uri.IsHexDigit))&&Version==1&&OrbitSpeed is >=0 and <=8&&Veil is >=.25 and <=.65&&
  Accent is {Length:7}&&Accent[0]=='#'&&Accent.Skip(1).All(Uri.IsHexDigit)&&
  new[]{Menu,Work,Detail,Chat}.All(x=>x==""||LocalPng(x));
 static bool LocalPng(string file)=>!string.IsNullOrWhiteSpace(file)&&
  Path.IsPathFullyQualified(file)&&!file.StartsWith(@"\\")&&
  Uri.TryCreate(file,UriKind.Absolute,out var uri)&&uri.IsFile&&!uri.IsUnc&&
  string.Equals(Path.GetExtension(file),".png",StringComparison.OrdinalIgnoreCase);
}
