using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Underworld.Scenarios;

public sealed class VoidModels : Scenario
{
    public override string Name => "void-models";
    public override string[] Games => new[] { "uw2" };
    public override string Cites => "UW2 LEV.ARK Void placements, goal 11 and CR37 sequence selection";
    string problem;
    public override Task Setup(ScenarioContext c) => Task.CompletedTask;

    public override async Task Act(ScenarioContext c)
    {
        var cfg = uwsettings.instance;
        var original = cfg.enhancements.crittermodels;
        var path = cfg.modelpath;
        string pack = OS.GetEnvironment("VOID_PACK");
        if (string.IsNullOrEmpty(pack)) { problem = "Set VOID_PACK to the model root"; return; }
        string[] subjects = { "skull", "hound", "mouth", "spiral", "fish", "lightning", "bare", "eye" };
        try
        {
            cfg.modelpath = pack;
            foreach (var mode in new[] { "model", "voxel" })
            {
                cfg.enhancements.crittermodels = mode;
                var counts = new int[subjects.Length];
                foreach (var (level, expected) in new[] { (65,8), (66,1), (67,1), (69,16), (71,7), (72,1) })
                {
                    Teleportation.CodeToRunOnTeleport = () => { };
                    Teleportation.Teleport(0, 63, 63, level, 0);
                    Teleportation.HandleTeleportation();
                    await c.Frames(3);
                    if (playerdat.dungeon_level != level) { problem = $"Could not enter level {level}"; return; }
                    int count = 0;
                    foreach (var o in UWTileMap.current_tilemap.LevelObjects)
                    {
                        if (o == null || (o.item_id != 124 && o.item_id != 125) || o.instance is not npc actor) continue;
                        int seq = o.npc_animation;
                        string location = $"{mode} level {level} index {o.index} sequence {seq}";
                        if (o.npc_goal != 11 || seq < 0 || seq >= subjects.Length ||
                            o.item_id != (seq == 4 || seq == 5 ? 125 : 124))
                        { problem = $"Unexpected Void record at {location}"; return; }
                        bool Matches()
                        {
                            var visual = actor.sprite.GetParent().GetChildren().OfType<Node3D>()
                                .FirstOrDefault(n => n.Visible && n.HasMethod("bind_game"));
                            if (visual == null || actor.sprite.Visible || !visual.Get("game_materials").AsBool()) return false;
                            var key = visual.Get("binding").AsGodotArray();
                            return key.Count == 3 && key[0].AsString() == subjects[seq] && key[1].AsString() == mode &&
                                   key[2].AsString() == System.IO.Path.Combine(pack, "uw2", "CR37");
                        }
                        if (!Matches()) { problem = $"Expected {subjects[seq]} at {location}"; return; }
                        if (counts[seq]++ == 0)
                        {
                            cfg.modelpath = pack + "/absent";
                            npc.RedrawAnimation(o);
                            if (!actor.sprite.Visible) { problem = $"Missing pack hid sprite at {location}"; return; }
                            cfg.modelpath = pack;
                            npc.RedrawAnimation(o);
                            if (!Matches()) { problem = $"Recovery failed at {location}"; return; }
                            cfg.enhancements.crittermodels = "sprite";
                            npc.RedrawAnimation(o);
                            if (!actor.sprite.Visible) { problem = $"Sprite mode failed at {location}"; return; }
                            cfg.enhancements.crittermodels = mode;
                            npc.RedrawAnimation(o);
                            if (!Matches()) { problem = $"Mode switch failed at {location}"; return; }
                        }
                        count++;
                    }
                    c.Note($"{mode} level {level} checked {count}/{expected}");
                    if (count != expected) { problem = $"Wrong placement count on level {level}"; return; }
                }
                c.Note($"{mode} placements {counts.Sum()} " + string.Join(", ", subjects.Select((s,i) => $"{s} {counts[i]}")));
                if (!counts.SequenceEqual(new[] {6,3,3,1,5,6,4,6})) { problem = "Unexpected subject totals"; return; }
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
