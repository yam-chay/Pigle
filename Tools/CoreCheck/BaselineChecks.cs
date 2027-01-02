using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Piglings.EditorTools;

// The balance baseline (#160): its numbers rise, they start from what is in the assets, and a number tuned by hand is never replaced.
partial class P{
static void BaselineChecks(){
 var nights=BaselineTable.Nights; bool Rising(int[] a)=>a.Zip(a.Skip(1),(x,y)=>y>x).All(x=>x);
 Check(nights.Length==15 && nights.Select(n=>n.File).Distinct().Count()==15,"baseline: 15 nights, each once");
 Check(nights.All(n=>n.Before.Length==n.After.Length && Rising(n.After)),"baseline: a night keeps its hours, and its goals rise");
 // Nights 9 (dodgers lead), 12 (plungers) and 14 (pathfinders) are lower than their neighbours: their wolfbots are the hard part (#163, #173).
 Check(Rising(nights.Where((n,i)=>i>=2 && i!=8 && i!=11 && i!=13).Select(n=>n.After[^1]).ToArray()),"baseline: from night 3 on, the last goal rises from night to night, but for the nights a hard kind leads");
 var stone=BaselineTable.StoneAfter; var old=BaselineTable.StoneBefore;
 Check(stone.Length==old.Length && stone[0]==0 && Rising(stone) && stone.Zip(BaselineTable.StoneEarlier,(a,b)=>a<=b).All(x=>x) && stone.Skip(6).SequenceEqual(BaselineTable.StoneEarlier.Skip(6)) && BaselineTable.IsEarlierStone(BaselineTable.StoneEarlier) && !BaselineTable.IsEarlierStone(stone),"baseline: as many stone levels as before; the onboarding's come sooner, none later, so no save loses a stone");
 Check(BaselineTable.StepFor(old,old,stone)==BaselineStep.Write && BaselineTable.StepFor(stone,old,stone)==BaselineStep.Done,"baseline: writes over the old numbers once");
 var tuned=(int[])old.Clone(); tuned[3]++;
 Check(BaselineTable.StepFor(tuned,old,stone)==BaselineStep.HandTuned && BaselineTable.StepFor(old.Take(5).ToArray(),old,stone)==BaselineStep.HandTuned,"baseline: one number tuned by hand, or a list of another length, stays");

 Check(nights.Where(n=>n.Earlier.Length>0).Select(n=>n.File).SequenceEqual(nights.Take(9).Select(n=>n.File).Append("Night_WiderStill")) && nights.All(n=>!n.IsEarlier(n.After) && !n.IsEarlier(n.Before) && n.Earlier.All(was=>was.Length==n.After.Length && n.IsEarlier(was) && n.After.Zip(was,(a,b)=>a<b).All(x=>x))),"baseline: nights 1 to 9 and 14 go from this tool's earlier numbers to lower ones, and their earlier numbers are known as ours");
 // Every asset has the numbers from before, the new ones, or somebody's own. The first two are the tool's; a list this file got wrong would look like the third.
 var dir=new DirectoryInfo(AppContext.BaseDirectory); while(dir!=null && !Directory.Exists(Path.Combine(dir.FullName,"Assets","_Piglings"))) dir=dir.Parent;
 var all=nights.Select(n=>(n.File,"thresholds",n.Before,n.After)).Append(("Throwable_Stone","levels",old,stone)).Append(("Throwable_Gravel","levels",BaselineTable.GravelBefore,BaselineTable.GravelAfter));
 foreach(var (file,field,before,after) in all){
  var hex=Regex.Match(File.ReadAllText(Path.Combine(dir.FullName,"Assets","_Piglings","Definitions",file+".asset")),"^  "+field+": ([0-9a-f]+)",RegexOptions.Multiline).Groups[1].Value;
  var now=Enumerable.Range(0,hex.Length/8).Select(i=>BitConverter.ToInt32(Convert.FromHexString(hex.Substring(i*8,8)))).ToArray();
  if(now.Length==0) Check(false,"baseline: no "+field+" in "+file);
  else if(!BaselineTable.IsGroupGoals(file,now) && !nights.Any(n=>n.File==file && n.IsEarlier(now)) && BaselineTable.StepFor(now,before,after)==BaselineStep.HandTuned) Console.WriteLine($"  baseline: {file} was tuned by hand: {string.Join(", ",now)}"); }
}}
