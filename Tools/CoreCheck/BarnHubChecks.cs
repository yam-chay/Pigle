using System;
using Piglings.Events; using Piglings.Meta; using Piglings.Simulation;

// #107 / #108: the barn hub — the night map's rule (which nights can be picked) and the picker spots' camera frames.
partial class P{
static void BarnHubChecks(){
 // --- The night map: Locked / Open / Won, from the save's dawns (CampaignPlan.StatusOf) ---
 { var plan=new CampaignPlan(new[]{"n1","n2","n3","n4"});
   var bus=new EventBus(); var prog=new Progression(bus,null); var p=prog.Profile;
   Check(plan.StatusOf(p,0)==NightStatus.Open && plan.StatusOf(p,1)==NightStatus.Locked && plan.StatusOf(p,3)==NightStatus.Locked,
         "night map, a new save: night 1 open, the rest locked");
   Check(plan.CanPlay(p,0) && !plan.CanPlay(p,1),"night map: only open (or won) nights can be picked");
   p.Dawns["n1"]=1;
   Check(plan.StatusOf(p,0)==NightStatus.Won && plan.StatusOf(p,1)==NightStatus.Open && plan.StatusOf(p,2)==NightStatus.Locked,
         "a dawn on night 1: it's won, night 2 opens (the Next night rule), night 3 stays locked");
   p.Dawns["n3"]=2;
   Check(plan.StatusOf(p,2)==NightStatus.Won && plan.StatusOf(p,3)==NightStatus.Open,
         "a dawn saved on a night counts as won even if the night before it isn't (a debug edit) — and opens the next");
   p.CurrentNight=1; p.Dawns.Remove("n1");
   Check(plan.StatusOf(p,1)==NightStatus.Open && plan.CanPlay(p,1),"the night the save is on is always open — the player is never stuck");
   Check(plan.StatusOf(p,-1)==NightStatus.Locked && plan.StatusOf(p,4)==NightStatus.Locked && !plan.CanPlay(p,9),
         "night map: outside the campaign = locked, never picked");
   Check(new CampaignPlan(new string[0]).StatusOf(p,0)==NightStatus.Locked,"no nights: nothing to pick");
   prog.Dispose(); }

 // --- The picker spots: a frame that sits to one side (CameraPose.X) ---
 { var barn=new CameraPose(1.16f,1.15f); var spot=new CameraPose(1f,0.6f,-1.5f);
   Check(barn.X==0f,"the whole-barn frames keep x = 0 (where the camera stands): nothing changes for Night / Doors / Barn room / Tower");
   var mid=CameraFraming.Between(barn,spot,0.5f);
   Check(Math.Abs(mid.X+0.75f)<1e-5f && Math.Abs(mid.Y-1.08f)<1e-5f && Math.Abs(mid.Size-0.875f)<1e-5f,
         "between: x moves with y and size (halfway is halfway)");
   Check(CameraFraming.Between(spot,barn,1f).X==0f,"back to the barn room: x lands exactly on 0");
   Check(Math.Abs(CameraFraming.Distance(new CameraPose(1f,1f,-3f),new CameraPose(5f,2f,0f))-5f)<1e-5f,
         "move distance counts sideways too (3 across, 4 down = 5): the descent from the night map gets its time");
   Check(CameraFraming.Distance(new CameraPose(2f,1f),new CameraPose(6f,3f))==4f,"x = 0 frames: the distance is the height difference, as before"); }
 { var s=CameraFraming.Spot(-1f,1.2f,0.4f,0.5f,0.3f,0.5f);
   Check(Math.Abs(s.X+1.5f)<1e-5f && s.Y==1.2f && Math.Abs(s.Size-0.6f)<1e-5f,
         "spot: centred on the thing (x relative to the camera's home), its half height + 50% padding");
   Check(Math.Abs(CameraFraming.Spot(0f,0f,0.1f,0.5f,0.8f,0f).Size-0.8f)<1e-5f,"spot: a small thing never zooms closer than Min Size");
   Check(CameraFraming.Spot(0f,0f,-0.4f,-1f,0f,0f).Size>0f,"spot: bad numbers (negative height / padding) still give a usable frame"); }
}
}
