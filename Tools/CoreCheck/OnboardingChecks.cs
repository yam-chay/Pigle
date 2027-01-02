using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Piglings.EditorTools;
using Piglings.Definitions;
using Piglings.Meta;
using Piglings.Presentation;
using Piglings.Simulation;

// The onboarding (#190): the order of the first nights as OnboardingTool writes it, what an old save keeps, and each lesson once.
partial class P{
// The campaign as the assets have it, by file: read from Campaign.asset and its guids, so the tool's "before" is held to what is really there.
static (List<string> nights,string[] pegs,string[][] slices,string[] start,string[] startPegs,bool written) CampaignFiles(){
 var dir=new DirectoryInfo(AppContext.BaseDirectory); while(dir!=null&&!Directory.Exists(Path.Combine(dir.FullName,"Assets"))) dir=dir.Parent; string defs=Path.Combine(dir.FullName,"Assets","_Piglings","Definitions");
 var names=Directory.GetFiles(defs,"*.asset.meta").ToDictionary(f=>Regex.Match(File.ReadAllText(f),"guid: (\\w+)").Groups[1].Value,f=>Path.GetFileName(f).Replace(".asset.meta",""));
 string text=File.ReadAllText(Path.Combine(defs,"Campaign.asset")).Replace("\r",""); string NameIn(string line)=>Regex.Match(line,"guid: (\\w+)") is var m&&m.Success&&names.TryGetValue(m.Groups[1].Value,out var n)?n:null;
 string Part(string from,string to){ int a=text.IndexOf("\n  "+from+":",StringComparison.Ordinal),b=text.IndexOf("\n  "+to+":",a+1,StringComparison.Ordinal); return text.Substring(a,b-a); }
 var entries=Regex.Split(Part("nights","saveName"),"\n  - night: ").Skip(1).Select(e=>e.Split('\n')).ToList();
 string[] List(string from,string to)=>Part(from,to).Split('\n').Select(NameIn).Where(n=>n!=null).ToArray();
 return (entries.Select(e=>NameIn(e[0])).ToList(),entries.Select(e=>NameIn(e[1])).ToArray(),entries.Select(e=>e.Skip(2).Select(NameIn).Where(n=>n!=null).ToArray()).ToArray(),List("startingSlices","weapon"),List("startingPegs","startingSlices"),Regex.IsMatch(text,"\n  onboardingRound: [1-9]")); }

static void OnboardingChecks(){
 var c=CampaignFiles(); var gifts=OnboardingTable.SliceOnDawn;
 // ---------- the order ----------
 Check(c.written||(c.start.SequenceEqual(OnboardingTable.StartingSlicesWere)&&gifts.All(g=>c.slices[c.nights.IndexOf(g.night)].SequenceEqual(g.was!=null?new[]{g.was}:new string[0]))),"onboarding: what the tool replaces is what the Campaign says today, so it will write");
 Check(gifts.All(g=>c.pegs[c.nights.IndexOf(g.night)]==g.peg),"onboarding: a floor arrives together with its own peg");
 { string dir=AppContext.BaseDirectory; while(!Directory.Exists(Path.Combine(dir,"Assets"))) dir=Path.GetDirectoryName(dir); string defs=Path.Combine(dir,"Assets","_Piglings","Definitions");
   string Field(string file,string field)=>Regex.Match(File.ReadAllText(Path.Combine(defs,file+".asset")),"^\\s+"+field+": (\\d+)",RegexOptions.Multiline).Groups[1].Value;
   Check(gifts.All(g=>Field(g.now,"partner")==Field(g.peg,"effect")&&Field(g.peg,"effect")!=""),"onboarding: and that peg is the one the floor answers, on their own assets"); }
 var start=OnboardingTable.StartingSlices; var tyre=WolfTreeTable.InviteNights;
 Check(c.nights.IndexOf(OnboardingTable.NightWithoutPegs)==0&&c.nights.IndexOf(OnboardingTable.JumperNight)==2&&c.nights.IndexOf(OnboardingTable.TallerNight)==3&&OnboardingTable.FloorsNow==3&&OnboardingTable.TwoPegNights.SequenceEqual(c.nights.Skip(1).Take(3))&&!start.Contains("Slice_barn_straw"),"onboarding: night 1 without pegs, the jumper on night 3, three floors on night 4, and no straw at the start");
 Check(tyre.SequenceEqual(c.nights.Skip(2)),"onboarding: a tyre on every night from night 3");
 { var goals=BaselineTable.Nights.Take(6).Select(n=>n.After).ToArray(); Check(goals.Zip(goals.Skip(1),(a,b)=>b[^1]>a[^1]).All(x=>x)&&goals.All(g=>g[0]>=75),"onboarding: the night's goal rises from night to night, and no first hour is over at a single touch"); }

 // ---------- the same, played: what each dawn gives ----------
 CampaignPlan Plan(bool now){ var slices=c.nights.Select((n,i)=>{ var g=gifts.FirstOrDefault(x=>x.night==n); var s=g.night==null?null:now?g.now:g.was; return (IReadOnlyList<string>)(s==null?new string[0]:new[]{s}); }).ToArray();
   return new CampaignPlan(c.nights,c.pegs,c.startPegs,now?OnboardingTable.StartingSlices:OnboardingTable.StartingSlicesWere,slices,null,now?OnboardingTable.LastShelfPlaceOnDawn:null,
     now?OnboardingTable.StartingSlicesWere.Select(s=>(s,(string)null)).Concat(gifts.Where(g=>g.was!=null).Select(g=>(g.was,g.night))):null); }
 var plan=Plan(true); var old=Plan(false); const int most=3; PlayerProfile Save(int dawns,bool begun){ var p=new PlayerProfile(); if(dawns>0) p.Weapon("stone").DirectHits=5; for(int i=0;i<dawns;i++) p.Dawns[c.nights[i]]=1; if(begun) p.LessonsBegun=true; return p; }
 { string bad=""; for(int d=0;d<=15;d++){ var p=Save(d,true); var s=plan.UnlockedSlices(p); int places=plan.ShelfPlacesOpen(p,most);
     bool ok=s.Contains("Slice_barn_straw")==(d>=3)&&s.Contains("Slice_barn_wood")==(d>=7)&&s.Contains("Slice_barn_brick")==(d>=12)&&places==(d>=8?3:2)&&gifts.All(g=>s.Contains(g.now)==plan.IsUnlocked(p,g.peg)); if(!ok) bad+=" "+d; }
   Check(bad=="","onboarding: straw at dawn 3, wood at 7, brick at 12, and the shelf's third place at 8"+bad); }
 { var p=Save(3,true); Check(string.Join(",",plan.ShelfFor(p,2))=="peg_bouncy"||string.Join(",",plan.ShelfFor(p,2))==c.startPegs[0],"onboarding: after dawn 3 the Bomb waits to be hung"); Ways.Learn(p,Lessons.HangPeg); Check(plan.ShelfFor(p,2).Count==2,"onboarding: who has hung one before finds the default shelf as it always was");
   var q=Save(3,false); Lessons.Begin(q,plan,most); Lessons.Again(q); Check(plan.ShelfFor(q,2).Count==2,"onboarding: learning it all again takes no peg off the shelf"); }

 // ---------- a save from before ----------
 { string bad=""; for(int d=0;d<=15;d++){ var p=Save(d,false); var had=old.UnlockedSlices(p); var shelf=old.ShelfFor(p,most); ProfileJson.Read(ProfileJson.Write(p),out p,out _);
     bool first=Lessons.Begin(p,plan,most), twice=Lessons.Begin(p,plan,most); var has=plan.UnlockedSlices(p); ProfileJson.Read(ProfileJson.Write(p),out var back,out _); var after=plan.UnlockedSlices(back);
     bool ok=first&&!twice&&(d==0?has.Count==1:had.All(has.Contains))&&has.SequenceEqual(after)&&back.LessonsBegun&&!Lessons.Begin(back,plan,most)&&(d==0||plan.ShelfFor(back,plan.ShelfPlacesOpen(back,most)).SequenceEqual(shelf)); if(!ok) bad+=" "+d; }
   Check(bad=="","old save: after any number of dawns it keeps every wall and every peg it had, once and through the file"+bad); }
 { var p=Save(5,false); p.Tower.AddRange(new[]{"Slice_barn_straw","Slice_barn_wood","Slice_barn"}); Lessons.Begin(p,plan,most); Check(plan.TowerFor(p,3).SequenceEqual(new[]{"Slice_barn_straw","Slice_barn_wood","Slice_barn"}),"old save: its tower stands as it was built"); }
 { var p=new PlayerProfile(); Lessons.Begin(p,plan,most); Check(!p.HasProgress&&p.KeptSlices.Count==0&&p.Learned.Count==0&&!ProfileJson.Write(new PlayerProfile()).Contains("lessons"),"a new save: nothing kept, nothing learned, and nothing to lose yet"); }

 // ---------- each lesson once ----------
 var fresh=new PlayerProfile(); Lessons.Begin(fresh,plan,most);
 { var shown=new List<string>(); string now=null; for(int i=0;i<50;i++){ now=Lessons.Next(fresh,now,_=>true); if(now==null) break; shown.Add(now); Check2(Lessons.Next(fresh,now,_=>true)==now); Ways.Learn(fresh,now); }
   Check(shown.Count==Lessons.All.Count&&shown.Distinct().Count()==shown.Count&&Lessons.Next(fresh,null,_=>true)==null&&_same,"lessons: every one of them once, one at a time, and then never again"); }
 { var p=new PlayerProfile(); var fits=new HashSet<string>{Lessons.Points}; string a=Lessons.Next(p,null,fits.Contains); fits.Add(Lessons.Throw); string b=Lessons.Next(p,a,fits.Contains); fits.Remove(Lessons.Points); string d=Lessons.Next(p,b,fits.Contains);
   Check(a==Lessons.Points&&b==Lessons.Points&&d==Lessons.Throw&&Lessons.Next(p,d,_=>false)==null,"lessons: one that shows stays while it fits, and the next waits for it"); }
 { bool was=Lessons.All.All(l=>fresh.Learned.Contains(l)); fresh.Dawns["Night_First"]=2; fresh.Oak.Add("goggles"); fresh.Learned.Add(Ways.TryAgain); Lessons.Again(fresh); ProfileJson.Read(ProfileJson.Write(fresh),out var back,out _);
   Check(was&&back.LessonsAgain&&!Ways.Knows(back,Ways.HoldMoon)&&Lessons.All.All(l=>!Ways.Knows(back,l))&&Ways.Knows(back,Ways.TryAgain)&&back.DawnsOn("Night_First")==2&&back.Oak.Count==1,"lessons: asked for once more they all come back, the moon's too, and nothing that was won is lost");
   Ways.Learn(back,Ways.HoldMoon); Check(Ways.Knows(back,Ways.HoldMoon),"lessons: and each is gone again once it is done"); }
 { var p=Save(4,false); p.Peg("peg_bouncy").Triggers.AddRange(new[]{5,2}); p.Peg("peg_bomb").Triggers.Add(1); p.Robot("wolfbot_jumper").Dropped=3; Lessons.Begin(p,plan,most);
   var left=Lessons.All.Where(l=>!Ways.Knows(p,l)).ToArray(); Check(left.SequenceEqual(new[]{Lessons.HangApple,Lessons.TakeBack,Lessons.ToOak,Lessons.ToWolfTree,Lessons.PlaceFloor,Lessons.SwapPeg}),"old save: it isn't taught what it did; only what it never touched is left: "+string.Join(" ",left)); }
 { var p=new PlayerProfile(); Lessons.Begin(p,plan,most); var broken=ProfileJson.Read(ProfileJson.Write(p).Replace("\"lessons\": {","\"lessons\": { \"keptSlices\": [3, \"\", null, \"x\"], \"keptShelfPlace\": 7,"),out var back,out _); Check(broken==ProfileReadResult.Ok&&back.LessonsBegun&&back.KeptSlices.SequenceEqual(new[]{"x"})&&!back.KeptShelfPlace,"lessons: a broken part never costs the save"); }

 // ---------- the ghost hand ----------
 { var g=new GhostDrag(); float last=-1f; bool smooth=true,there=true,line=true; int rounds=0; for(int i=0;i<60*20;i++){ float a=g.Along; bool again=a<last; if(again) rounds++; smooth&=again||a-last<0.06f||last<0f; there&=!g.Down||g.Seen>=1f; line&=!(a>0f&&a<1f)||g.Down; last=a; g.Step(1f/60f); }
   g.Restart(); Check(g.Seen==0f&&!g.Down&&rounds>=5&&smooth&&there&&line,"ghost hand: it comes, presses, drags with the line all the way, lets go and comes again"); g.Step(1e6f); Check(g.Seen>=0f&&g.Seen<=1f,"ghost hand: a long wait does it no harm"); }
 Check(LessonShapes.Hand(LessonShapes.TipX,LessonShapes.TipY-0.05f)<0f&&LessonShapes.Hand(LessonShapes.TipX,LessonShapes.TipY+0.03f)>0f&&LessonShapes.Hand(0.1f,-0.4f)<0f&&LessonShapes.Hand(0.7f,0.7f)>0.2f,"ghost hand: the finger's tip is where it says");

 // ---------- the words ----------
 { var dir=new DirectoryInfo(AppContext.BaseDirectory); while(dir!=null&&!Directory.Exists(Path.Combine(dir.FullName,"Assets"))) dir=dir.Parent; string scripts=Path.Combine(dir.FullName,"Assets","_Piglings","Scripts");
   var words=File.ReadAllLines(Path.Combine(scripts,"Definitions","UiTextsDefinition.cs")).Select(l=>Regex.Match(l,"public string (lesson\\w+) = \"(.*)\";")).Where(m=>m.Success).ToDictionary(m=>m.Groups[1].Value,m=>m.Groups[2].Value);
   string view=File.ReadAllText(Path.Combine(scripts,"Presentation","LessonTags.cs")),guide=File.ReadAllText(Path.Combine(scripts,"Simulation","LessonGuide.cs")); var wrong=new List<string>();
   foreach(var w in words){ if(w.Value.Length>42||w.Value!=UiWording.Fix(w.Value)||w.Value.EndsWith(".")) wrong.Add(w.Key); if(!view.Contains("t."+w.Key)) wrong.Add(w.Key+" is never said"); }
   foreach(var f in typeof(Lessons).GetFields().Where(f=>f.IsLiteral)) if(!guide.Contains("case Lessons."+f.Name+":")) wrong.Add(f.Name+" has no moment");
   Check(words.Count>0&&wrong.Count==0,"lessons: short words, all of them used, and every lesson has its moment"+(wrong.Count>0?": "+string.Join(", ",wrong):"")); }
}
static bool _same=true; static void Check2(bool ok)=>_same&=ok;
}
