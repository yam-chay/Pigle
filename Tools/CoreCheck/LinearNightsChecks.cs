using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using Piglings.Meta;

// The linear run of nights (#135): the table keeps to one new thing a night, and a save survives nights being added between its own.
partial class P{
static void LinearNightsChecks(){
 // --- The table, read out of the editor tool (it can't compile here) ---
 { var dir=new DirectoryInfo(AppContext.BaseDirectory);
   while(dir!=null && !Directory.Exists(Path.Combine(dir.FullName,"Assets","_Piglings"))) dir=dir.Parent;
   var path=dir==null?null:Path.Combine(dir.FullName,"Assets","_Piglings","Editor","LinearNightsTool.cs");
   if(path==null||!File.Exists(path)){ Check(false,"nights: couldn't find LinearNightsTool.cs"); return; }
   var rows=new List<(string file,string id,int floors,int wider,float climb,float every,int[] targets)>();
   foreach(Match m in Regex.Matches(File.ReadAllText(path),"new Row\\(\"(\\w+)\",\\s*(null|\"\\w+\"),([^)]*)\\)")){
     var n=m.Groups[3].Value.Split(','); float F(int i)=>float.Parse(n[i].Trim().TrimEnd('f'),CultureInfo.InvariantCulture);
     var targets=new int[n.Length-4]; for(int i=0;i<targets.Length;i++) targets[i]=int.Parse(n[i+4].Trim());
     rows.Add((m.Groups[1].Value,m.Groups[2].Value,(int)F(0),(int)F(1),F(2),F(3),targets)); }
   Check(rows.Count==15 && rows[2].file=="Night_01" && rows[6].file=="Night_02" && rows[11].file=="Night_03","nights: 15, with Night_01, 02 and 03 as nights 3, 7 and 12");
   var files=new HashSet<string>(); var ids=new HashSet<string>(); bool names=true,rising=true,oneStep=true,height=true;
   for(int i=0;i<rows.Count;i++){
     var r=rows[i]; names&=files.Add(r.file) && (r.id=="null" || ids.Add(r.id));
     for(int k=1;k<r.targets.Length;k++) rising&=r.targets[k]>r.targets[k-1];
     height&=r.floors>=2 && r.floors<=5 && r.wider>=0 && r.wider<=3 && (r.wider>0 || r.climb==0f);
     if(i==0) continue;
     var b=rows[i-1]; rising&=r.targets[^1]>b.targets[^1];
     int steps=(r.floors-b.floors)+(r.wider-b.wider)+(r.targets.Length-b.targets.Length)+(r.every<b.every?1:0);
     bool never=r.floors<b.floors || r.wider<b.wider || r.targets.Length<b.targets.Length || r.every>b.every || (r.climb!=b.climb && r.wider==b.wider);
     bool newPeg=b.id=="null";   // the night after a gift: the peg is the new thing
     if(never || steps!=(newPeg?0:1)){ oneStep=false; Console.WriteLine($"  night {i+1} ({r.file}): {steps} new things"); } }
   Check(names,"nights: every file and id once");
   Check(rising,"nights: the targets rise inside a night, and its last one from night to night");
   Check(height,"nights: 2 to 5 floors, 0 to 3 columns wider, a slower climb only on a wider wall");
   Check(oneStep,"nights: exactly one new thing each (a floor, a width, an hour, more wolfbots, or the peg the night before gave), never a step back"); }

 // --- A save from the three-night campaign ---
 { var before=new[]{"night_01","night_02","night_03"};
   var plan=new CampaignPlan(new[]{"a","night_01","b","night_02","c","night_03","d"},new[]{null,"peg_bomb",null,"peg_splitter",null,"peg_gravity",null},
                             new[]{"peg_bouncy"},nightsBefore:before);
   var fresh=new PlayerProfile(); Check(plan.CurrentNight(fresh)==0 && plan.StatusOf(fresh,1)==NightStatus.Locked,"nights: a new save starts on the new night 1");
   var old=new PlayerProfile{CurrentNight=2}; old.Dawns["night_01"]=2; old.Dawns["night_02"]=1;
   Check(plan.CurrentNight(old)==5 && new PlayerProfile{CurrentNight=9} is var far && plan.CurrentNight(far)==5,"nights: a save on the old third night is still on that night, in its new place");
   Check(plan.IsUnlocked(old,"peg_bomb") && plan.IsUnlocked(old,"peg_splitter") && !plan.IsUnlocked(old,"peg_gravity"),"nights: an old save keeps what its dawns unlocked");
   Check(plan.StatusOf(old,0)==NightStatus.Open && plan.StatusOf(old,2)==NightStatus.Open && plan.StatusOf(old,3)==NightStatus.Won && plan.StatusOf(old,4)==NightStatus.Open && plan.StatusOf(old,6)==NightStatus.Locked,
     "nights: nights added before one the player won are open, the ones after stay locked");
   Check(ProfileEdits.NightsWon(old,plan)==4 && old.DawnsOn("night_02")==1,"nights: how far the player got counts over the new nights between");
   var p=new PlayerProfile(); ProfileEdits.SetCurrentNight(p,plan,3);
   Check(p.CurrentNightId=="night_02" && new CampaignPlan(before).CurrentNight(p)==1,"nights: a newer save knows its night by id, back in the three nights too");
   Check(ProfileJson.Read(ProfileJson.Write(p),out var back,out _)==ProfileReadResult.Ok && back.CurrentNightId=="night_02" && back.CurrentNight==3,"nights: the id is in the save");
   Check(ProfileJson.Read("{\"version\":1,\"campaign\":{\"night\":1}}",out var noId,out _)==ProfileReadResult.Ok && plan.CurrentNight(noId)==3
         && ProfileJson.Read("{\"version\":1,\"campaign\":{\"nightId\":4}}",out _,out _)==ProfileReadResult.Corrupt,"nights: a save without an id reads by the old order; an id that isn't text is corrupt"); }
}
}
