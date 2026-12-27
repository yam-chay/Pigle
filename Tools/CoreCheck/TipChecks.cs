using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Piglings.Definitions;
using Piglings.EditorTools;
using Piglings.Meta;
using Piglings.Presentation;
using Piglings.Simulation;

partial class P{
// The little wooden tags (#162): when one comes and goes, where it hangs, its words, and the switch in the save.
static void TipChecks(){
 const float dt=1f/60f;
 // ---------- when: the mouse ----------
 TipClock Fresh(){ var k=new TipClock(); k.Mouse(dt,0,0,0,false); k.Mouse(dt,0,300,300,false); return k; }     // it has moved once
 void Rest(TipClock k,int on,float seconds,float x=100,float y=100){ for(float t=0;t<seconds;t+=dt) k.Mouse(dt,on,x,y,false); }
 var c=Fresh(); Rest(c,7,1.45f); bool early=c.Open!=0; Rest(c,7,.1f);
 Check(!early && c.Open==7,"tags: the mouse rests on a thing a second and a half, and not less");
 Rest(c,7,20f); Check(c.Open==7,"tags: it stays as long as the mouse does");
 c.Mouse(dt,7,103,102,false); Check(c.Open==7,"tags: a trembling hand is still a resting one");
 c.Mouse(dt,7,115,100,false); Check(c.Open==0,"tags: a move hides it at once, on the same thing too");
 Rest(c,8,.25f,115,130); Check(c.Open==8,"tags: with one just out the next comes quickly");
 c.Mouse(dt,0,300,300,false); Rest(c,0,2f,300,300); Rest(c,9,.6f,400,300); Check(c.Open==0,"tags: a while later it takes the whole rest again");
 c=Fresh(); Rest(c,7,2f); c.Mouse(dt,7,100,100,true); bool gone=c.Open==0; Rest(c,7,5f); Check(gone && c.Open==0,"tags: a press hides it, and nothing comes back over what the press did until the mouse moves");
 c.Mouse(dt,7,140,100,false); Rest(c,7,1.6f,140,100); Check(c.Open==7,"tags: then it does");
 c=Fresh(); Rest(c,0,1f); Rest(c,5,3f); Check(c.Open==0,"tags: a wolfbot that climbs under a resting hand brings nothing out");
 c=Fresh(); for(int i=0;i<600;i++) c.Mouse(dt,7,100+i,100,false); Check(c.Open==0,"tags: nothing comes out under a hand that moves");
 c=Fresh(); Rest(c,7,2f); c.Block(false); bool blocked=c.Open==0; Rest(c,7,3f); Check(blocked && c.Open==0,"tags: a throw or the camera takes it away, and it doesn't come back by itself");
 // ---------- when: the finger ----------
 void Finger(TipClock k,int on,float seconds,bool down,float x=100,float y=100){ for(float t=0;t<seconds;t+=dt) k.Finger(dt,on,x,y,down); }
 c=new TipClock(); Finger(c,7,.4f,true); bool taken=c.Held; Finger(c,7,.2f,true); Check(!taken && c.Open==7 && c.Held,"tags: a finger is held half a second, and from then on the touch is the tag's");
 Finger(c,0,.5f,true); Check(c.Open==7,"tags: with the game's hands off, the thing under the finger isn't asked again");
 Finger(c,0,4f,false); bool stays=c.Open==7 && !c.Held; Finger(c,0,2f,false); Check(stays && c.Open==0,"tags: after the finger lifts it stays five seconds");
 c=new TipClock(); Finger(c,7,1f,true); Finger(c,0,1f,false); c.Finger(dt,3,50,50,true); Check(c.Open==0 && !c.Held,"tags: a tap hides it, and the tap is the game's");
 c=new TipClock(); Finger(c,7,.3f,true); Finger(c,7,3f,true,140,100); Check(c.Open==0 && !c.Held,"tags: a drag never turns into one");
 c=new TipClock(); Finger(c,7,1f,true); c.Block(true); bool own=c.Held && c.Open==0; c.Finger(dt,7,100,100,true); own&=c.Held; Finger(c,7,2f,true); own&=c.Open==0; c.Finger(dt,0,100,100,false); Check(own && !c.Held,"tags: taken away under a held finger, the touch still does nothing else until it lifts");
 // ---------- where from ----------
 Check(FlowSteps.TagsMayShow(FlowState.BarnRoom)&&FlowSteps.TagsMayShow(FlowState.Tower)&&FlowSteps.TagsMayShow(FlowState.PegPicker)&&FlowSteps.TagsMayShow(FlowState.WeaponPicker)&&FlowSteps.TagsMayShow(FlowState.NightMap)&&FlowSteps.TagsMayShow(FlowState.Night)
  && new[]{FlowState.Boot,FlowState.Rising,FlowState.Settling,FlowState.PostRun,FlowState.WhatOpened,FlowState.RoofNews,FlowState.Descending,FlowState.Leaving,FlowState.ChangingNight,FlowState.NewStones}.All(s=>!FlowSteps.TagsMayShow(s)),"tags: only where the player stands and looks, never while something plays by itself");

 // ---------- where: real things, as shares of the 16:9 picture (y down; from the screenshots of test build 8 and the stone choice's stage) ----------
 var things=new List<(string name,float x,float y,float w,float h,bool rows,string line)>{
  ("sign",.41f,.12f,.18f,.13f,false,"sign"),("stars",.435f,.18f,.13f,.03f,false,"signStars"),("cord",.345f,.335f,.05f,.255f,false,"cord"),("drum",.4f,.365f,.2f,.215f,false,"drum"),("shelf peg",.49f,.6f,.022f,.05f,false,"pegBomb"),
  ("materials",.51f,.68f,.14f,.13f,false,"materials"),("stones",.455f,.82f,.13f,.1f,false,"pile"),("refill",.557f,.835f,.047f,.07f,false,"refill"),("pig",.355f,.66f,.095f,.24f,false,"pig"),("TIPS",.602f,.585f,.052f,.1f,false,"tips"),
  ("map moon",.505f,.02f,.06f,.11f,false,"mapMoon"),("first star",.236f,.12f,.016f,.028f,false,"mapStar"),("last star",.749f,.12f,.016f,.028f,false,"mapLocked"),("map sign",.467f,.545f,.066f,.05f,false,"mapSign"),("map barn",.411f,.36f,.177f,.62f,true,"mapBarn"),
  ("board: top hour",.07f,.18f,.153f,.062f,true,"laterHour"),("board: next",.07f,.56f,.153f,.05f,true,"nextHour"),("board: left",.07f,.61f,.153f,.11f,true,"toHour"),("board: hour",.07f,.73f,.153f,.04f,true,"hour"),("board: best",.07f,.855f,.153f,.04f,true,"best"),("board: dawn",.07f,.12f,.153f,.05f,true,"dawn"),
  ("night moon",.9f,.055f,.05f,.09f,false,"moon"),("low star",.92f,.48f,.02f,.03f,false,"star"),("roof stones",.585f,.18f,.03f,.045f,false,"nightPile"),("roof pegs",.51f,.07f,.082f,.04f,false,"nightPegs"),("roof pig",.525f,.12f,.05f,.1f,false,"pig"),
  ("golden line",.395f,.285f,.31f,.02f,false,"line"),("top floor",.395f,.305f,.31f,.13f,false,"wallRed"),("low floor",.395f,.86f,.31f,.13f,false,"wallBrick"),("wolfbot at the foot",.394f,.92f,.03f,.055f,false,"plungers"),("wall peg",.495f,.75f,.022f,.04f,false,"pegGravity"),
  ("wolf",.775f,.57f,.115f,.24f,false,"wolf"),("tree",.875f,.57f,.115f,.255f,false,"tree"),("lead",.938f,.68f,.03f,.075f,false,"pathfinder"),("guest at the edge",.965f,.68f,.02f,.05f,false,"dodger"),
  ("stone pile",.336f,.3f,.328f,.406f,false,"stoneOn"),("its neighbour",0f,.33f,.27f,.23f,false,"stoneOther"),("bar",.18f,.8f,.5f,.074f,false,"stoneBar"),("last evolution",.8f,.79f,.067f,.108f,false,"stoneLater"),("stats: first",.446f,.035f,.495f,.092f,true,"statPieces"),("stats: last",.446f,.59f,.495f,.092f,true,"statPerHour"),("back",.02f,.036f,.114f,.09f,false,"back"),
  ("heap",.75f,.68f,.2f,.2f,false,"heap")};
 var words=TipTable.All.ToDictionary(t=>t.id,t=>t);
 // A letter of the game's font is about half as wide as it is high; written a little wide here, so the real one always fits.
 float Wide(string s,float size)=>s.Length*size*.55f;
 var outside=new List<string>(); var over=new List<string>(); var small=new List<string>(); int hung=0;
 foreach(var (screenW,screenH,dpi,view) in new[]{(1920f,1080f,96f,"16:9"),(1280f,720f,96f,"16:9 window"),(2560f,1080f,96f,"wide"),(1170f,2532f,288f,"phone, upright"),(2532f,1170f,288f,"phone, on its side"),(500f,900f,96f,"narrow window")}){
  float pw=Math.Min(screenW,screenH*16f/9f), ph=pw*9f/16f, px=(screenW-pw)/2f, py=(screenH-ph)/2f; var picture=new TipBox(px,py,pw,ph);
  foreach(var t in things) foreach(bool finger in new[]{false,true}) foreach(var (hx,hy) in new[]{(.5f,.5f),(.1f,.2f),(.9f,.85f)}){
   var thing=new TipBox(px+t.x*pw,py+(1f-t.y-t.h)*ph,t.w*pw,t.h*ph); var (id,title,line)=words[t.line]; TipPlace at=default; float letters=TipPlace.LetterSize(pw,dpi), first=letters;
   for(int tries=0;tries<4;tries++,letters*=.88f){                         // as TipsView does
    var parts=line.Split(' '); var broken=TipPlace.Break(parts,parts.Select(w=>Wide(w,letters)).ToArray(),letters*.25f,TipPlace.MostWide(pw,letters)); var rows=broken.Split('\n'); float pad=letters*.85f;
    float w2=Math.Max(rows.Max(r=>Wide(r,letters)),Wide(title,letters*1.32f))+pad*2f, h2=pad*1.5f+letters*1.32f*1.15f+rows.Length*letters*1.15f;
    at=TipPlace.For(picture,thing,thing.X+hx*thing.W,thing.Y+hy*thing.H,finger,t.rows,w2,h2,letters); if(at.Clear) break; }
   string who=$"{t.name} ({view}{(finger?", finger":"")})"; hung++;
   var b=at.Box; if(b.X<picture.X-.01f||b.Y<picture.Y-.01f||b.Right>picture.Right+.01f||b.Top>picture.Top+.01f) outside.Add(who);
   if(!at.Clear||b.Over(thing)>0f) over.Add(who); else if(letters<first*.85f && view!="phone, upright" && view!="narrow window") small.Add(who);
   if(at.KnotX<thing.X-.01f||at.KnotX>thing.Right+.01f||at.KnotY<thing.Y-.01f||at.KnotY>thing.Top+.01f) outside.Add("the knot of "+who);
  }}
 Check(hung>1000 && outside.Count==0,$"tag's place: always inside the picture, tied to its thing ({hung} tried)"+(outside.Count>0?": "+string.Join("; ",outside.Distinct().Take(8)):""));
 Check(over.Count==0,"tag's place: never over its own thing or under the hand, on every screen"+(over.Count>0?$" ({over.Count}): "+string.Join("; ",over.Distinct().Take(12)):""));
 Check(small.Count==0,"tag's place: on a wide screen the letters keep their size"+(small.Count>0?": "+string.Join("; ",small.Distinct().Take(8)):""));
 { var row=new TipBox(134,500,294,60); var beside=TipPlace.For(new TipBox(0,0,1920,1080),row,250,530,false,true,300,110,28); Check(beside.Side==TipSide.Right,"tag's place: a row of the board has it beside the board, not over the next hour");
   var up=TipPlace.For(new TipBox(0,0,1920,1080),new TipBox(900,500,60,60),930,530,true,false,300,110,28); Check(up.Side==TipSide.Above,"tag's place: over a finger, not under the palm");
   var none=TipPlace.For(new TipBox(0,0,400,300),new TipBox(20,20,360,260),200,150,false,false,300,110,28); Check(!none.Clear,"tag's place: a thing as big as the picture leaves no room, and it says so"); }
 Check(TipPlace.LetterSize(700,96)==16f && TipPlace.LetterSize(1920,96)>27f && TipPlace.LetterSize(1170,288)==48f && TipPlace.LetterSize(1280,0)>=16f,"tag's letters: never under 16 points on any screen");
 { var parts="Choose the pegs you take into the night.".Split(' '); var broken=TipPlace.Break(parts,parts.Select(w=>(float)w.Length).ToArray(),1f,30f).Split('\n'); Check(broken.Length==2 && Math.Abs(broken[0].Length-broken[1].Length)<8 && string.Join(" ",broken)==string.Join(" ",parts),"tag's line: two even lines, no lonely word");
   Check(TipPlace.Break(new[]{""},new[]{0f},1f,30f)=="" && TipPlace.Break(new[]{"Short."},new[]{6f},1f,30f)=="Short.","tag's line: an empty one and a single word are left alone"); }

 // ---------- the words ----------
 var wrong=new List<string>();
 foreach(var (id,title,line) in TipTable.All){
  if(Regex.Replace(title,"\\{\\w+\\}","").Any(char.IsLower)) wrong.Add(id+": the title isn't all capitals");
  if(UiWording.Fix(line)!=line) wrong.Add($"{id}: \"{UiWording.Fix(line)}\"");
  if(!line.EndsWith(".")||line.Length>68) wrong.Add(id+$": {line.Length} letters, or no full stop");
  if(Regex.IsMatch(title+" "+line,"\\b(robots?|enem(y|ies)|wolves|danger line|warning line|slices?|score|weapons?|copies|material)\\b",RegexOptions.IgnoreCase)&&!Regex.IsMatch(line,"^Score this")&&id!="materials") wrong.Add(id+": a word the game doesn't use for it");
  if((title+line).Contains('\'')||(title+line).Contains('—')) wrong.Add(id+": a straight quote or a dash");
  foreach(Match m in Regex.Matches(title+line,"\\{(\\w+)\\}")) if(!new[]{"night","hour","mult","name"}.Contains(m.Groups[1].Value)) wrong.Add(id+": nobody fills "+m.Value);
 }
 Check(wrong.Count==0,$"tags' words: all {TipTable.All.Length} short, one voice, one glossary"+(wrong.Count>0?": "+string.Join("; ",wrong):""));
 Check(words.Count==TipTable.All.Length,"tags' words: every thing once");
 var dir=new DirectoryInfo(AppContext.BaseDirectory); while(dir!=null&&!Directory.Exists(Path.Combine(dir.FullName,"Assets"))) dir=dir.Parent;
 string views=Path.Combine(dir.FullName,"Assets","_Piglings","Scripts","Presentation"), all=string.Join("\n",new[]{"BarnTips","StoneTips","SkyTips","NightTips"}.Select(f=>File.ReadAllText(Path.Combine(views,f+".cs"))));
 var asked=Regex.Matches(all,"\"([a-z][A-Za-z]+)\"").Cast<Match>().Select(m=>m.Groups[1].Value).Distinct().ToList();
 var orphan=TipTable.All.Select(t=>t.id).Except(asked).ToList(); var mute=asked.Except(TipTable.All.Select(t=>t.id)).ToList();
 Check(orphan.Count==0 && mute.Count==0,"tags' words: every thing the hand can find has words, and no words wait for nothing"+(orphan.Count+mute.Count>0?$": unused {string.Join(", ",orphan)}; no words {string.Join(", ",mute)}":""));

 // ---------- the switch ----------
 var save=new PlayerProfile(); Check(!save.TipsOff && !ProfileJson.Write(save).Contains("tipsOff"),"TIPS: on in a new save");
 save.TipsOff=true; ProfileJson.Read(ProfileJson.Write(save),out var back,out _); Check(back!=null && back.TipsOff && !back.HasProgress,"TIPS: off stays off, and is no progress to lose");
 ProfileJson.Read(ProfileJson.Write(save).Replace("\"tipsOff\": true","\"tipsOff\": \"maybe\""),out back,out _); Check(back!=null && !back.TipsOff,"TIPS: a switch that can't be read never costs the save");
}}
