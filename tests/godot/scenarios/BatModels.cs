using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Underworld.Scenarios;

public sealed class BatModels : Scenario
{
    public override string Name => "bat-models";
    public override string[] Games => new[] { "uw2" };
    public override string Cites => "UW2 CR01, CR.AN flight, frontal combat and death slots";
    string problem;
    public override Task Setup(ScenarioContext c) => Task.CompletedTask;

    public override async Task Act(ScenarioContext c)
    {
        var cfg = uwsettings.instance;
        var original = cfg.enhancements.crittermodels;
        var path = cfg.modelpath;
        string pack = OS.GetEnvironment("BAT_PACK");
        if (string.IsNullOrEmpty(pack)) { problem = "Set BAT_PACK to the model root"; return; }
        int[] lengths = {6,6,6,5,5,5,5,5};
        try
        {
            cfg.modelpath = pack;
            int[] totals = {0,0};
            foreach (var (level, caves, vampires) in new[] {
                (3,11,0), (4,12,0), (5,13,0), (51,0,3), (52,0,2),
                (58,9,5), (69,0,7), (71,0,4), (73,0,3) })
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
                    if (o == null || o.item_id is not (65 or 66) || o.instance is not npc actor) continue;
                    int slot = o.item_id - 65;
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
                                n.Get("binding").AsGodotArray()[1].AsString() != System.IO.Path.Combine(pack,"uw2","CR01",slot.ToString()))
                            { problem = $"Wrong bat binding at {label}"; return; }
                            int headings = totals[slot] == 0 ? 8 : 1;
                            for (int h=0; h<headings; h++)
                            for (int seq=0; seq<8; seq++)
                            for (short f=0; f<lengths[seq]; f++)
                            {
                                int angle = (h+4)%8;
                                actor.SetAnimSprite(seq,f,angle);
                                int expected = seq is >=2 and <=6 && angle is not (3 or 4 or 5) ? 0 : seq;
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
                                    for(int i=0;i<rig.GetBoneCount();i++)
                                        if (rig.GetBoneName(i).ToString().StartsWith("Fire") && rig.GetBonePoseScale(i).Length()>.01f)
                                        { problem=$"Fire persisted after death at {label}"; return; }
                                }
                                o.npc_goal=(byte)npc.npc_goals.npc_goal_petrified;
                                actor.SetAnimSprite(0,0,4);
                                if(!actor.sprite.Visible) { problem=$"Petrified bat lost sprite {label}"; return; }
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
                c.Note($"Level {level} cave {counts[0]} vampire {counts[1]} both modes");
                if (counts[0]!=caves || counts[1]!=vampires) { problem=$"Wrong bat count on {level}"; return; }
            }
            c.Note($"Each mode checked {totals.Sum()} bats and {(totals.Sum()+14)*lengths.Sum()} frame requests");
        }
        finally { cfg.modelpath=path; cfg.enhancements.crittermodels=original; }
    }
    public override string Assert(ScenarioContext c) => problem;
}
