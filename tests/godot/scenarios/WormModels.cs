using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Underworld.Scenarios;

public sealed class WormModels : Scenario
{
    public override string Name => "worm-models";
    public override string[] Games => new[] { "uw2" };
    public override string Cites => "UW2 CR00, CR.AN crawl, frontal combat and death slots";
    string problem;
    public override Task Setup(ScenarioContext c) => Task.CompletedTask;

    public override async Task Act(ScenarioContext c)
    {
        var cfg = uwsettings.instance;
        var original = cfg.enhancements.crittermodels;
        var path = cfg.modelpath;
        string pack = OS.GetEnvironment("WORM_PACK");
        if (string.IsNullOrEmpty(pack)) { problem = "Set WORM_PACK to the model root"; return; }
        int[] lengths = {4,6,6,5,5,5,5,3};
        try
        {
            cfg.modelpath = pack;
            int[] totals = {0,0,0};
            foreach (var (level, rot, blood, white) in new[] {
                (3,18,0,0), (4,0,10,0), (25,0,0,7), (26,0,0,3),
                (44,2,0,0), (52,2,3,0), (57,1,0,0) })
            {
                cfg.enhancements.crittermodels = "sprite";
                Teleportation.CodeToRunOnTeleport = () => { };
                Teleportation.Teleport(0, 63, 63, level, 0);
                Teleportation.HandleTeleportation();
                await c.Frames(3);
                if (playerdat.dungeon_level != level) { problem = $"Could not enter {level}"; return; }
                int[] counts = {0,0,0};
                foreach (var o in UWTileMap.current_tilemap.LevelObjects)
                {
                    if (o == null || o.item_id is not (64 or 78 or 80) || o.instance is not npc actor) continue;
                    int slot = o.item_id switch { 64 => 0, 78 => 1, _ => 2 };
                    var frame = o.AnimationFrame;
                    var anim = o.npc_animation;
                    var goal = o.npc_goal;
                    try
                    {
                        foreach (var mode in new[]{"model","voxel"})
                        {
                            cfg.enhancements.crittermodels = mode;
                            string label = $"{mode} {level}/{o.index}";
                            actor.SetAnimSprite(0,0,4);
                            var n = actor.sprite.GetParent().GetChildren().OfType<Node3D>()
                                .FirstOrDefault(child => child.Visible && child.HasMethod("show_frame"));
                            if (actor.sprite.Visible || n == null || n.Get("binding").AsGodotArray()[0].AsString()!=mode ||
                                n.Get("binding").AsGodotArray()[1].AsString() != System.IO.Path.Combine(pack,"uw2","CR00",slot.ToString()))
                            { problem = $"Wrong worm binding at {label}"; return; }
                            int headings = totals[slot] == 0 ? 8 : 1;
                            for (int h=0; h<headings; h++)
                            for (int seq=0; seq<8; seq++)
                            for (short f=0; f<lengths[seq]; f++)
                            {
                                int angle = (h+4)%8;
                                actor.SetAnimSprite(seq,f,angle);
                                int expected = seq is >=3 and <=6 && angle is not (3 or 4 or 5) ? 1 : seq;
                                if (actor.sprite.Visible || !n.Visible || n.Get("current_sequence").AsInt32()!=expected ||
                                    n.Get("current_frame").AsInt32()!=f)
                                { problem = $"Bad pose {label} heading {angle} seq {seq} frame {f}"; return; }
                            }
                            actor.SetAnimSprite(0,0,4);
                            if (totals[slot] == 0)
                            {
                                if (mode=="model")
                                {
                                    var rig=(Skeleton3D)n.FindChildren("*","Skeleton3D",true,false).Single();
                                    if (rig.GetBoneCount()!=76) { problem=$"Wrong rig {label}"; return; }
                                    for (int i=0; i<rig.GetBoneCount(); i++)
                                    {
                                        string name = rig.GetBoneName(i).ToString();
                                        if ((name.StartsWith("Burst") || name.StartsWith("Eye")) &&
                                            rig.GetBonePoseScale(i).Length()>.01f)
                                        { problem=$"Attack or death effect leaked into idle at {label}"; return; }
                                    }
                                    int eye = rig.FindBone("Eye -1");
                                    if (eye < 0) { problem=$"Missing eye at {label}"; return; }
                                    for (int seq=3; seq<=6; seq++)
                                    {
                                        actor.SetAnimSprite(seq,3,4);
                                        float fourth = rig.GetBonePoseScale(eye).X;
                                        actor.SetAnimSprite(seq,4,4);
                                        float fifth = rig.GetBonePoseScale(eye).X;
                                        if ((seq==3 ? fourth : fifth)<.98f || (seq==3 ? fifth : fourth)>.8f)
                                        { problem=$"Wrong bite timing {label} seq {seq}: {fourth}, {fifth}"; return; }
                                    }
                                }
                                o.npc_goal=(byte)npc.npc_goals.npc_goal_petrified;
                                actor.SetAnimSprite(0,0,4);
                                if(!actor.sprite.Visible) { problem=$"Petrified worm lost sprite {label}"; return; }
                                o.npc_goal=goal;
                                cfg.modelpath=pack+"/absent";
                                actor.SetAnimSprite(0,0,4);
                                if(!actor.sprite.Visible) { problem=$"Missing pack lost sprite {label}"; return; }
                                cfg.modelpath=pack;
                                actor.SetAnimSprite(0,0,4);
                                if(actor.sprite.Visible) { problem=$"Recovery failed {label}"; return; }
                            }
                            cfg.enhancements.crittermodels="sprite";
                            actor.SetAnimSprite(anim,frame,4);
                            if(!actor.sprite.Visible) { problem=$"Sprite mode failed {label}"; return; }
                        }
                    }
                    finally { o.AnimationFrame=frame; o.npc_animation=anim; o.npc_goal=goal; }
                    counts[slot]++;
                    totals[slot]++;
                    await c.Frames(1);
                }
                c.Note($"Level {level} rotworm {counts[0]} bloodworm {counts[1]} white {counts[2]} both modes");
                if (counts[0]!=rot || counts[1]!=blood || counts[2]!=white) { problem=$"Wrong worm count on {level}"; return; }
            }
            c.Note($"Each mode checked {totals.Sum()} worms and {(totals.Sum()+21)*lengths.Sum()} frame requests");
        }
        finally { cfg.modelpath=path; cfg.enhancements.crittermodels=original; }
    }
    public override string Assert(ScenarioContext c) => problem;
}
