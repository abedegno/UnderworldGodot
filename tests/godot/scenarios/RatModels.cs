using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Underworld.Scenarios;

public sealed class RatModels : Scenario
{
    public override string Name => "rat-models";
    public override string[] Games => new[] { "uw2" };
    public override string Cites => "UW2 CR02, CR.AN movement, frontal combat and death slots";
    string problem;
    public override Task Setup(ScenarioContext c) => Task.CompletedTask;

    public override async Task Act(ScenarioContext c)
    {
        var cfg = uwsettings.instance;
        var original = cfg.enhancements.crittermodels;
        var path = cfg.modelpath;
        string pack = OS.GetEnvironment("RAT_PACK");
        if (string.IsNullOrEmpty(pack)) { problem = "Set RAT_PACK to the model root"; return; }
        int[] lengths = {5,6,6,6,6,6,6,5};
        try
        {
            cfg.modelpath = pack;
            int[] totals = {0,0};
            foreach (var (level, tan, grey) in new[] {
                (1,1,0), (2,0,1), (3,2,0), (4,13,1), (5,2,0), (12,1,0), (17,0,1), (18,0,8),
                (25,2,0), (44,2,1), (50,0,2), (51,0,1), (52,0,1), (57,9,0), (59,6,0), (73,0,1) })
            {
                cfg.enhancements.crittermodels = "sprite";
                Teleportation.CodeToRunOnTeleport = () => { };
                Teleportation.Teleport(0, 63, 63, level, 0);
                Teleportation.HandleTeleportation();
                await c.Frames(3);
                if (playerdat.dungeon_level != level) { problem = $"Could not enter {level}"; return; }
                int[] counts = {0,0};
                foreach (var o in UWTileMap.current_tilemap.LevelObjects)
                {
                    if (o == null || o.item_id is not (67 or 68) || o.instance is not npc actor) continue;
                    int slot = o.item_id - 67;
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
                                n.Get("binding").AsGodotArray()[1].AsString() != System.IO.Path.Combine(pack,"uw2","CR02",slot.ToString()))
                            { problem = $"Wrong rat binding at {label}"; return; }
                            int headings = totals[slot] == 0 ? 8 : 1;
                            for (int h=0; h<headings; h++)
                            for (int seq=0; seq<8; seq++)
                            for (short f=0; f<lengths[seq]; f++)
                            {
                                int angle = (h+4)%8;
                                actor.SetAnimSprite(seq,f,angle);
                                bool combat = seq is >= 2 and <= 6;
                                int expected = combat ? angle switch { 1 or 7 => 0, 0 or 2 or 6 => 2, _ => seq } : seq;
                                int expectedFrame = expected == 0 && f == 5 ? 4 : f;
                                if (seq == 2 && angle == 6 && f == 5) { expected = 0; expectedFrame = 0; }
                                if (actor.sprite.Visible || !n.Visible || n.Get("current_sequence").AsInt32()!=expected ||
                                    n.Get("current_frame").AsInt32()!=expectedFrame)
                                { problem = $"Bad pose {label} heading {angle} seq {seq} frame {f}"; return; }
                            }
                            actor.SetAnimSprite(0,0,4);
                            if (totals[slot] == 0)
                            {
                                if (mode=="model")
                                {
                                    var rig=(Skeleton3D)n.FindChildren("*","Skeleton3D",true,false).Single();
                                    if (rig.GetBoneCount()!=33 || !rig.GetBoneGlobalPose(rig.FindBone("Head")).Origin.IsFinite())
                                    { problem=$"Invalid rat skeleton at {label}"; return; }
                                }
                                o.npc_goal=(byte)npc.npc_goals.npc_goal_petrified;
                                actor.SetAnimSprite(0,0,4);
                                if(!actor.sprite.Visible) { problem=$"Petrified rat lost sprite {label}"; return; }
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
                c.Note($"Level {level} tan {counts[0]} grey {counts[1]} both modes");
                if (counts[0]!=tan || counts[1]!=grey) { problem=$"Wrong rat count on {level}"; return; }
            }
            c.Note($"Each mode checked {totals.Sum()} rats and {(totals.Sum()+14)*lengths.Sum()} frame requests");
        }
        finally { cfg.modelpath=path; cfg.enhancements.crittermodels=original; }
    }
    public override string Assert(ScenarioContext c) => problem;
}
