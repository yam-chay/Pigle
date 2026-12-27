using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Piglings.Definitions;
using Piglings.EditorTools;
using Piglings.Meta;
using Piglings.Presentation;
using Piglings.Rules;
using Piglings.Simulation;

partial class P{
// #181: one unit on the ladder, the corrected words, and the tags that say the way on.
static void UiFixChecks(){
 // ---------- the ladder ----------
 { var goal=new NightGoal(new[]{4750,9750,19500,38000},1,1); int sum=0; for(int h=1;h<=4;h++) sum+=goal.HourGap(h);
   Check(goal.HourGap(1)==4750 && goal.HourGap(2)==5000 && goal.HourGap(3)==9750 && sum==38000,"ladder: every rung is what its hour takes, and together they make the night"); 
   Check(goal.ScoreAtThreshold(2)-goal.ScoreAtThreshold(1)==goal.HourGap(2),"ladder: as an hour begins, the big number is what its rung said"); }

 // ---------- the words ----------
 var dir=new DirectoryInfo(AppContext.BaseDirectory); while(dir!=null&&!Directory.Exists(Path.Combine(dir.FullName,"Assets"))) dir=dir.Parent;
 string game=Path.Combine(dir.FullName,"Assets","_Piglings");
 var code=File.ReadAllLines(Path.Combine(game,"Scripts","Definitions","UiTextsDefinition.cs")).Select(l=>Regex.Match(l,"^\\s*public string (\\w+) = \"((?:[^\"\\\\]|\\\\.)*)\";")).Where(m=>m.Success).ToDictionary(m=>m.Groups[1].Value,m=>m.Groups[2].Value);
 var wrong=new List<string>();
 foreach(var (field,now,was) in UiFixTable.Texts){
  if(!code.TryGetValue(field,out var says)) wrong.Add(field+" isn't a text"); else if(says!=now) wrong.Add($"{field}: the code says \"{says}\"");
  // popupChain is the one that changes what it says: the hour's multiplier for the hour's number (#185).
  if(was.Length==0||was.Contains(now)) wrong.Add(field+": nothing to correct"); if(UiWording.Fix(now)!=now) wrong.Add(field+": capitals");
  var names=Regex.Matches(now,"\\{\\w+\\}").Select(m=>m.Value).OrderBy(n=>n); if(field!="popupChain") foreach(var w in was) if(!Regex.Matches(w,"\\{\\w+\\}").Select(m=>m.Value).OrderBy(n=>n).SequenceEqual(names)) wrong.Add(field+": other {names} than before"); }
 foreach(var (id,title,line) in UiFixTable.TipsWere) if(!TipTable.All.Any(t=>t.id==id && (t.title!=title||t.line!=line))) wrong.Add("tag "+id);
 Check(wrong.Count==0,$"texts: the {UiFixTable.Texts.Length} corrected ones say the same in the asset and in the code"+(wrong.Count>0?": "+string.Join("; ",wrong):""));

 // ---------- the way on: once ----------
 { var p=new PlayerProfile(); bool fresh=!Ways.Knows(p,Ways.HoldMoon)&&!Ways.Knows(p,Ways.TryAgain)&&!Ways.Knows(p,Ways.ToBarn)&&!ProfileJson.Write(p).Contains("learned");
   bool first=Ways.Learn(p,Ways.TryAgain), again=Ways.Learn(p,Ways.TryAgain); ProfileJson.Read(ProfileJson.Write(p),out var back,out _);
   Check(fresh && first && !again && back!=null && Ways.Knows(back,Ways.TryAgain) && !Ways.Knows(back,Ways.ToBarn) && !back.HasProgress,"way on: a new save knows nothing, what was done once stays learned, and is no progress to lose");
   var old=new PlayerProfile(); old.Weapon("stone").DirectHits=3; Check(Ways.Knows(old,Ways.HoldMoon) && !Ways.Knows(old,Ways.TryAgain),"way on: a save with a night in it has held the moon");
   var broken=ProfileJson.Read(ProfileJson.Write(p).Replace("\"learned\": [","\"learned\": [ 7, \"\", null,"),out back,out _); Check(broken==ProfileReadResult.Ok && Ways.Knows(back,Ways.TryAgain) && back.Learned.Count==1,"way on: a broken list never costs the save"); }

 // ---------- where they hang ----------
 var bad=new List<string>(); int hung=0;
 foreach(var (screenW,screenH,dpi,view) in new[]{(1920f,1080f,96f,"16:9"),(1280f,720f,96f,"window"),(2560f,1080f,96f,"wide"),(1170f,2532f,288f,"phone, upright"),(2532f,1170f,288f,"phone, on its side")}){
  float pw=Math.Min(screenW,screenH*16f/9f), ph=pw*9f/16f, px=(screenW-pw)/2f, py=(screenH-ph)/2f; var picture=new TipBox(px,py,pw,ph);
  float letters=TipPlace.HangingLetters(pw,dpi); if(letters<ph*.02f) bad.Add("small letters: "+view);
  TipPlace Hang(string words,TipBox thing,bool above)=>TipPlace.Hang(picture,thing,above,words.Length*letters*.48f+letters*1.7f,letters*2.43f,letters);
  void In(string who,TipPlace at,TipBox thing){ hung++; var b=at.Box; if(!at.Clear||b.X<px||b.Right>px+pw||b.Y<py||b.Top>py+ph||b.Over(thing)>0f||at.KnotX<b.X||at.KnotX>b.Right) bad.Add(who+" ("+view+")"); }
  // The night map's moon anywhere on its way.
  for(int i=0;i<=20;i++){ var moon=new TipBox(px+(.05f+.045f*i)*pw-.03f*pw,py+.84f*ph,.06f*pw,.11f*ph); In("Hold the moon",Hang(code["wayHoldMoon"],moon,false),moon); }
  // After a loss: the moon in the corner (0.94, 0.86), the doors under the small barn.
  var corner=new TipBox(px+.915f*pw,py+.815f*ph,.05f*pw,.09f*ph); var tryAgain=Hang(code["buttonRetry"],corner,false); In("Try again",tryAgain,corner);
  var doors=new TipBox(px+.468f*pw,py+.093f*ph,.064f*pw,.087f*ph); In("To the barn",Hang(code["buttonToBarn"],doors,true),doors);
  // The page's last hour stays readable: its word, its number, its star, and a string three stones wide.
  float s=pw/SummaryPage.Width, right=px+(SummaryPage.HourX(6,7)+SummaryPage.StoneStepX+SummaryPage.StoneSize/2f)*s; if(tryAgain.Box.X<right) bad.Add($"Try again over hour 7 ({view}, {right-tryAgain.Box.X:0} px)");
 }
 Check(hung>100 && bad.Count==0,$"way on: the tags hang inside the picture and off their things ({hung} tried)"+(bad.Count>0?": "+string.Join("; ",bad.Distinct().Take(8)):""));
}}
