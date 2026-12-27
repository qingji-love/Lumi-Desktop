// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Lumi Desktop contributors
// In-memory style contract. For theme.json field names see the v1 creator guide.
using System;
using System.IO;
using System.Linq;

public sealed record ThemeStyle {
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
 public bool Valid()=>Size is >=12 and <=17&&Round is >=0 and <=30&&Glass is >=.8 and <=1&&
  Font is "Microsoft YaHei UI" or "SimSun" or "SimHei" or "KaiTi"&&
  new[]{Tint,Ink}.All(c=>c is {Length:7}&&c[0]=='#'&&c.Skip(1).All(Uri.IsHexDigit))&&Version==1&&OrbitSpeed is >=0 and <=8&&Veil is >=.25 and <=.65&&
  Accent is {Length:7}&&Accent[0]=='#'&&Accent.Skip(1).All(Uri.IsHexDigit)&&
  new[]{Menu,Work,Detail,Chat}.All(x=>x==""||LocalPng(x));
 static bool LocalPng(string file)=>!string.IsNullOrWhiteSpace(file)&&
  Path.IsPathFullyQualified(file)&&!file.StartsWith(@"\\")&&
  Uri.TryCreate(file,UriKind.Absolute,out var uri)&&uri.IsFile&&!uri.IsUnc&&
  string.Equals(Path.GetExtension(file),".png",StringComparison.OrdinalIgnoreCase);
}
