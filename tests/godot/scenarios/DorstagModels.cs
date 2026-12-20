using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Underworld.Scenarios;

public sealed class DorstagModels : Cr30FighterModels
{
    public DorstagModels() : base("Dorstag", 99, 110, 1) { }
}

public sealed class JospurModels : Cr30FighterModels
{
    public JospurModels() : base("Jospur", 103, 121, 0) { }
}

public sealed class GeoffreyModels : Cr30FighterModels
{
    public GeoffreyModels() : base("Geoffrey", 133, 121, 0, 1) { }
}

public sealed class RelkModels : Cr30FighterModels
{
    public RelkModels() : base("Relk", 49, 108, 2, 17) { }
}

public abstract class Cr30FighterModels : Scenario
{
    readonly string fighter;
    readonly int identity, item, palette, level;
    string Pack => OS.GetEnvironment(fighter.ToUpperInvariant() + "_PACK");

    protected Cr30FighterModels(string fighter, int identity, int item, int palette, int level = 57)
    {
        this.fighter = fighter;
        this.identity = identity;
        this.item = item;
        this.palette = palette;
        this.level = level;
    }

    public override string Name => fighter.ToLowerInvariant() + "-models";
    public override string[] Games => new[] { "uw2" };
    public override string Cites => $"UW2 level {level}, NPC {identity}, CR30 slot {palette}";
    string problem;
    public override Task Setup(ScenarioContext c) => Task.CompletedTask;
    public override async Task Act(ScenarioContext c)
    {
        if (playerdat.dungeon_level != level)
        {
            Teleportation.CodeToRunOnTeleport = () => { };
            if (level == 57)
                Teleportation.Teleport(0, 4, 52, 57, 0);
            else if (level == 17)
                Teleportation.Teleport(0, 0x3F, 0x3F, 17, 0);
            else
            {
                problem = $"Expected to start on level {level}";
                return;
            }
            Teleportation.HandleTeleportation();
            await c.Frames(3);
        }
        if (playerdat.dungeon_level != level)
        {
            problem = $"Expected level {level}, got {playerdat.dungeon_level}";
            return;
        }
        await Check(c,identity);
    }
    async Task Check(ScenarioContext c,int who)
    {
        var cfg = uwsettings.instance;
        var path = cfg.modelpath;
        var original = cfg.enhancements.crittermodels;
        var o = UWTileMap.current_tilemap.LevelObjects.FirstOrDefault(x => x != null && x.npc_whoami==who && x.item_id==item && x.instance is npc);
        if (o == null) { problem = $"{fighter} absent on level {playerdat.dungeon_level}"; return; }
        var actor = (npc)o.instance;
        var frame = o.AnimationFrame;
        var goal = o.npc_goal;
        try
        {
            cfg.modelpath=Pack;
            foreach (var mode in new[]{"model","voxel"})
            {
                cfg.enhancements.crittermodels=mode;
                if (this is RelkModels)
                {
                    var guards = UWTileMap.current_tilemap.LevelObjects
                        .Where(x => x != null && x.item_id == item && (x.npc_whoami == 40 || x.npc_whoami == 60) && x.instance is npc)
                        .ToArray();
                    if (guards.Length != 9) problem ??= $"Expected nine guards, got {guards.Length}";
                    foreach (var guard in guards)
                    {
                        npc.RedrawAnimation(guard);
                        var sibling = (npc)guard.instance;
                        var model = sibling.sprite.GetParent().GetChildren().OfType<Node3D>()
                            .FirstOrDefault(n => n.HasMethod("show_frame") && n.Visible);
                        if (!sibling.sprite.Visible && (model == null || !model.Get("binding").AsGodotArray()[1].AsString().EndsWith("/orange")))
                            problem ??= $"Guard {guard.index} used a named model";
                    }
                    c.Note($"{mode} checked {guards.Length} shared guards");
                }
                int count=0;
                for (int seq=0;seq<8;seq++)
                {
                    for (short f=0;f<(seq==7 ? 5 : 6);f++)
                    {
                        actor.SetAnimSprite(seq,f,0);
                        var node=actor.sprite.GetParent().GetChildren().OfType<Node3D>().FirstOrDefault(n=>n.HasMethod("show_frame") && n.Visible);
                        if (actor.sprite.Visible || node==null || node.Get("binding").AsGodotArray()[0].AsString()!=mode || !node.Get("binding").AsGodotArray()[1].AsString().EndsWith("/"+who) || node.Get("current_sequence").AsInt32()!=seq || node.Get("current_frame").AsInt32()!=f)
                        { problem ??= $"{mode} sequence {seq} frame {f} failed, sprite={actor.sprite.Visible}, actual={o.AnimationFrame}"; }
                        else count++;
                    }
                    await c.Frames(1);
                }
                c.Note($"{mode} {fighter} {who} index {o.index} frames {count}/47");
                o.npc_goal=(byte)npc.npc_goals.npc_goal_petrified;
                npc.RedrawAnimation(o);
                if (!actor.sprite.Visible) problem ??= "petrified sprite hidden";
                o.npc_goal=goal;
                npc.RedrawAnimation(o);
                if (actor.sprite.Visible) problem ??= "model did not recover";
                cfg.modelpath+="/absent";
                npc.RedrawAnimation(o);
                if (!actor.sprite.Visible) problem ??= "missing pack hid sprite";
                cfg.modelpath=Pack;
            }
            cfg.enhancements.crittermodels="sprite";
            npc.RedrawAnimation(o);
            if (!actor.sprite.Visible) problem ??= "sprite mode failed";
        }
        finally
        {
            cfg.modelpath=path;
            cfg.enhancements.crittermodels=original;
            o.npc_goal=goal;
            o.AnimationFrame=frame;
            npc.RedrawAnimation(o);
        }
        await c.Frames(2);
    }
    public override string Assert(ScenarioContext c) => problem;
}
