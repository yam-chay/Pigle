using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Piglings.Definitions;

// #127: the game's font (Lilita One) has no arrows and only Latin letters. The words written in code must stay inside it, and no script may bring
// its own font: texts made in code take TextMesh Pro's default, which the editor tool sets.
partial class P{
static void GameFontChecks(){
 // What the font has past the English keyboard (read from the file's own table, 2026-12-25).
 const string beyond="¡¢£¤¥¦§¨©ª«¬®°±²³´µ¶·¸¹º»¼½¾¿ÀÁÂÃÄÅÆÇÈÉÊËÌÍÎÏÐÑÒÓÔÕÖ×ØÙÚÛÜÝÞßàáâãäåæçèéêëìíîïðñòóôõö÷øùúûüýþÿıŒœˆ˚˜–—‘’‚“”„•…‹›⁄€™−";
 bool Has(char c)=>(c>=' '&&c<='~')||beyond.IndexOf(c)>=0;
 var dir=new DirectoryInfo(AppContext.BaseDirectory); while(dir!=null&&!Directory.Exists(Path.Combine(dir.FullName,"Assets"))) dir=dir.Parent;
 if(dir==null){ Check(false,"game font: couldn't find the Assets folder"); return; }
 string game=Path.Combine(dir.FullName,"Assets","_Piglings"), scripts=Path.Combine(game,"Scripts");

 int texts=0; var mixed=new List<string>(); var bad=new List<string>();
 foreach(var line in File.ReadAllLines(Path.Combine(scripts,"Definitions","UiTextsDefinition.cs"))){
  var m=Regex.Match(line,"^\\s*public string (\\w+) = \"((?:[^\"\\\\]|\\\\.)*)\";"); if(!m.Success) continue;
  if(UiWording.Fix(m.Groups[2].Value)!=m.Groups[2].Value) mixed.Add($"{m.Groups[1].Value}: {m.Groups[2].Value}");
  texts++; foreach(char c in m.Groups[2].Value) if(!Has(c)) bad.Add($"{m.Groups[1].Value} has {c} (U+{(int)c:X4})"); }
 Check(texts>80 && bad.Count==0,$"game font: it can write all {texts} UI texts"+(bad.Count>0?": "+string.Join("; ",bad):""));

 Check(mixed.Count==0,"capitals: a title is all capitals, everything else is a sentence"+(mixed.Count>0?": "+string.Join("; ",mixed):""));
 Check(UiWording.Fix("REtry night")=="Retry night"&&UiWording.Fix("best throw")=="Best throw"&&UiWording.Fix("To the Barn")=="To the barn"&&UiWording.Fix("I SEE DAWN!")=="I SEE DAWN!","capitals: the mixed ones are put right, a title stays");
 Check(UiWording.Fix("{score} × {mult} × H{hour}")=="{score} × {mult} × H{hour}"&&UiWording.Fix("{wolves} · depth {depth}")=="{wolves} · depth {depth}"&&UiWording.Fix("+{hits} hits")=="+{hits} hits"&&UiWording.Fix("Start over? Your progress")=="Start over? Your progress","capitals: values, H1 and a second sentence are left alone");

 // The tool's own list of basics: a character the font lacks would make it complain on every run.
 var tool=File.ReadAllText(Path.Combine(game,"Editor","GameFontTool.cs"));
 var basics=Regex.Match(tool,"Basics = \"([^\"]+)\"").Groups[1].Value;
 Check(basics.Length>5 && basics.All(Has),"game font: it has every character the font tool asks for");

 var own=Directory.GetFiles(scripts,"*.cs",SearchOption.AllDirectories).Where(f=>Regex.IsMatch(File.ReadAllText(f),@"\.font\s*=[^=]|TMP_FontAsset")).Select(Path.GetFileName).ToList();
 Check(own.Count==0,"game font: no script sets a font of its own"+(own.Count>0?": "+string.Join(", ",own):""));
}
}
