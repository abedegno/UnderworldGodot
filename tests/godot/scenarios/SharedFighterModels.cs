using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Underworld.Scenarios;

public sealed class SharedFighterModels : Scenario
{
    public override string Name => "shared-fighter-models";
    public override string[] Games => new[] { "uw2" };
    public override string Cites => "UW2 CR30 guards and warriors on levels 1, 17, 18 and 57";
    string problem;
    public override Task Setup(ScenarioContext c) => Task.CompletedTask;

    public override async Task Act(ScenarioContext c)
    {
        var cfg = uwsettings.instance;
        var original = cfg.enhancements.crittermodels;
        var path = cfg.modelpath;
        try
        {
            cfg.modelpath = OS.GetEnvironment("SHARED_PACK");
            foreach (var (level, item, colour, indices) in new[]
            {
                (1, 121, "green", new[]{230,231,248}),
                (17, 108, "orange", new[]{225,227,228,229,230,231,232,233,255}),
                (18, 108, "orange", new[]{252}),
                (57, 121, "green", new[]{199,200,203,205,206,207,209,210,237,239,240,246,247,231,234,235,236})
            })
            {
                cfg.enhancements.crittermodels = "sprite";
                if (playerdat.dungeon_level != level)
                {
                    Teleportation.CodeToRunOnTeleport = () => { };
                    Teleportation.Teleport(0, level == 57 ? 4 : 63, level == 57 ? 52 : 63, (byte)level, 0);
                    Teleportation.HandleTeleportation();
                    await c.Frames(3);
                }
                if (playerdat.dungeon_level != level) { problem = $"Could not enter {level}"; return; }
                foreach (var mode in new[]{"model","voxel"})
                {
                    cfg.enhancements.crittermodels = mode;
                    foreach (var index in indices)
                    {
                        var obj = UWTileMap.current_tilemap.LevelObjects[index];
                        if (obj?.item_id != item || obj.instance is not npc actor)
                        { problem = $"Missing fighter {level}/{index}"; return; }
                        var saved = obj.AnimationFrame;
                        for (int seq=0; seq<8; seq++)
                        for (short f=0; f<(seq==7 ? 5 : 6); f++)
                        {
                            actor.SetAnimSprite(seq,f,0);
                            var node = actor.sprite.GetParent().GetChildren().OfType<Node3D>()
                                .FirstOrDefault(n => n.HasMethod("show_frame") && n.Visible);
                            if (actor.sprite.Visible || node == null ||
                                node.Get("binding").AsGodotArray()[0].AsString() != mode ||
                                !node.Get("binding").AsGodotArray()[1].AsString().EndsWith("/"+colour) ||
                                node.Get("current_sequence").AsInt32()!=seq || node.Get("current_frame").AsInt32()!=f)
                            { problem = $"{level}/{index} {mode} failed at {seq}/{f}"; return; }
                        }
                        obj.AnimationFrame = saved;
                        cfg.modelpath += "/absent";
                        npc.RedrawAnimation(obj);
                        cfg.modelpath = OS.GetEnvironment("SHARED_PACK");
                        if (!actor.sprite.Visible) { problem = $"Missing pack hid {index}"; return; }
                    }
                    c.Note($"Level {level} {mode} {indices.Length} {colour} placements x 47 frames");
                    await c.Frames(1);
                }
            }
        }
        finally
        {
            cfg.modelpath = path;
            cfg.enhancements.crittermodels = original;
        }
    }
    public override string Assert(ScenarioContext c) => problem;
}
