using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Underworld.Scenarios;

public sealed class DorstagModels : Uw2FighterModels
{
    public DorstagModels() : base("Dorstag", 99, 110, 1) { }
}

public sealed class JospurModels : Uw2FighterModels
{
    public JospurModels() : base("Jospur", 103, 121, 0) { }
}

public sealed class GeoffreyModels : Uw2FighterModels
{
    public GeoffreyModels() : base("Geoffrey", 133, 121, 0, 1) { }
}

public sealed class RelkModels : Uw2FighterModels
{
    public RelkModels() : base("Relk", 49, 108, 2, 17) { }
}

public sealed class JuliaModels : Uw2FighterModels
{
    public JuliaModels() : base("Julia", 135, 120, 0, 1, "CR31") { }
}

public sealed class NamedNpcModels : Uw2FighterModels
{
    public NamedNpcModels(string name, int who, int item, int palette, int level, string body)
        : base(name, who, item, palette, level, body) { }
}

public abstract class Uw2FighterModels : Scenario
{
    readonly string fighter;
    readonly int identity, item, palette, level;
    readonly string Body;
    string Pack => OS.GetEnvironment(fighter.ToUpperInvariant() + "_PACK");

    protected Uw2FighterModels(string fighter, int identity, int item, int palette, int level = 57, string body = "CR30")
    {
        this.fighter = fighter;
        this.identity = identity;
        this.item = item;
        this.palette = palette;
        this.level = level;
        Body = body;
    }

    public override string Name => fighter.ToLowerInvariant() + "-models";
    public override string[] Games => new[] { "uw2" };
    public override string Cites => $"UW2 level {level}, NPC {identity}, {Body} slot {palette}";
    string problem;
    public override Task Setup(ScenarioContext c) => Task.CompletedTask;
    public override async Task Act(ScenarioContext c)
    {
        if (playerdat.dungeon_level != level)
        {
            Teleportation.CodeToRunOnTeleport = () => { };
            if (level == 50 && identity == 25)
                Teleportation.Teleport(0, 32, 18, 50, 0);
            else if (level == 50 && identity == 28)
                Teleportation.Teleport(0, 32, 41, 50, 0);
            else if (level == 50)
                Teleportation.Teleport(0, identity == 26 ? 37 : 28, identity == 26 ? 33 : 47, 50, 0);
            else if (level == 51)
                Teleportation.Teleport(0, 46, 27, 51, 0);
            else if (level == 59)
                Teleportation.Teleport(0, 63, 63, 59, 0);
            else if (level == 25)
                Teleportation.Teleport(0, 63, 63, 25, 0);
            else if (level == 14)
                Teleportation.Teleport(0, 63, 63, 14, 0);
            else if (level == 52)
                Teleportation.Teleport(0, 30, 32, 52, 0);
            else if (level == 58)
                Teleportation.Teleport(0, 55, 4, 58, 0);
            else if (level == 26)
                Teleportation.Teleport(0, 7, 21, 26, 0);
            else if (level == 41)
                Teleportation.Teleport(0, 0x3F, 0x3F, 41, 0);
            else if (level == 65)
                Teleportation.Teleport(0, 10, 55, 65, 0);
            else if (level == 68)
                Teleportation.Teleport(0, 6, 3, 68, 0);
            else if (level == 69)
                Teleportation.Teleport(0, 6, 34, 69, 0);
            else if (level == 57)
                Teleportation.Teleport(0, 4, 52, 57, 0);
            else if (level == 12)
                Teleportation.Teleport(0, 36, 33, 12, 0);
            else if (level == 16)
                Teleportation.Teleport(0, 27, 32, 16, 0);
            else if (level == 3)
                Teleportation.Teleport(0, 22, 46, 3, 0);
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
        // Mors Gotha starts off tile. Draw the real record only in this test,
        // without moving it into the map or changing any quest flags.
        if (Body == "CR31" && identity == 47)
        {
            var record = UWTileMap.current_tilemap.LevelObjects[level == 1 ? 243 : 240];
            if (record == null || record.npc_whoami != identity || record.item_id != item)
            {
                problem = $"Missing Mors Gotha record on level {level}";
                return;
            }
            var previous = record.instance;
            var animation = record.npc_animation;
            var frame = record.AnimationFrame;
            try
            {
                if (previous == null) ObjectCreator.RenderObject(record, UWTileMap.current_tilemap);
                await Check(c,identity);
            }
            finally
            {
                if (previous == null && record.instance is npc actor)
                {
                    actor.sprite.GetParent().QueueFree();
                    record.instance = null;
                }
                record.npc_animation = animation;
                record.AnimationFrame = frame;
            }
            return;
        }
        if (Body == "CR31" && level == 57)
        {
            foreach (var (index, who) in new[] { (204,102), (208,102), (219,102), (241,102),
                (243,102), (244,102), (232,0), (233,106) })
            {
                await Check(c,who,index);
                if (problem != null) return;
            }
            return;
        }
        if (Body == "CR32" && level == 57 && identity == 102)
        {
            await Check(c,102,245);
            if (problem == null) await Check(c,106,230);
            return;
        }
        int expectedIndex = (Body, identity, level) switch
        {
            ("CR26", 97, 57) => 229,
            ("CR26", 105, 17) => 226,
            ("CR16", 34, 51) => 238,
            ("CR16", 26, 50) => 255,
            ("CR22", 74, 25) => 230,
            ("CR20", 4, 14) => 255,
            ("CR20", 101, 59) => 255,
            ("CR20", 85, 65) => 248,
            ("CR20", 86, 69) => 242,
            ("CR36", 29, 52) => 252,
            ("CR05", 30, 52) => 255,
            ("CR16", 73, 26) => 251,
            ("CR16", 28, 50) => 254,
            ("CR16", 25, 50) => 251,
            ("CR16", 24, 50) => 253,
            ("CR26", 32, 52) => 250,
            ("CR26", 88, 41) => 252,
            ("CR26", 81, 65) => 242,
            ("CR33", 44, 17) => 251,
            ("CR33", 82, 68) => 250,
            ("CR33", 42, 17) => 254,
            ("CR33", 137, 1) => 245,
            ("CR33", 138, 1) => 216,
            ("CR32", 72, 26) => 252,
            ("CR32", 80, 69) => 254,
            ("CR32", 0, 69) => 224,
            ("CR32", 100, 57) => 251,
            ("CR32", 6, 16) => 255,
            ("CR32", 43, 17) => 244,
            ("CR32", 52, 17) => 249,
            ("CR32", 56, 17) => 241,
            ("CR32", 57, 17) => 242,
            ("CR32", 7, 12) => 253,
            ("CR32", 8, 12) => 252,
            ("CR32", 128, 3) => 226,
            _ => -1
        };
        await Check(c, identity, expectedIndex);
        if (Body == "CR20" && fighter == "Garg" && problem == null)
        {
            var cfg = uwsettings.instance;
            var path = cfg.modelpath;
            var original = cfg.enhancements.crittermodels;
            try
            {
                cfg.modelpath = Pack;
                foreach (var (map, slot, id) in new[] { (59,255,101), (65,248,85), (69,242,86) })
                {
                    cfg.enhancements.crittermodels = "sprite";
                    Teleportation.CodeToRunOnTeleport = () => { };
                    Teleportation.Teleport(0, 63, 63, (byte)map, 0);
                    Teleportation.HandleTeleportation();
                    await c.Frames(3);
                    var peer = UWTileMap.current_tilemap.LevelObjects[slot];
                    if (playerdat.dungeon_level != map || peer?.item_id != 92 || peer.npc_whoami != id || peer.instance is not npc troll)
                    { problem = $"Missing troll {id} on {map}"; return; }
                    foreach (var mode in new[] {"model","voxel"})
                    {
                        cfg.enhancements.crittermodels = mode;
                        npc.RedrawAnimation(peer);
                        if (troll.sprite.GetParent().GetChildren().OfType<Node3D>().Any(n => n.Visible &&
                            n.HasMethod("show_frame") && n.Get("binding").AsGodotArray()[1].AsString().EndsWith("/CR20/4")))
                        { problem = $"Garg leaked to {id} on {map}"; return; }
                    }
                    c.Note($"Checked other great troll {id} level {map} index {slot}");
                }
            }
            finally
            {
                cfg.modelpath = path;
                cfg.enhancements.crittermodels = original;
            }
        }
    }
    async Task Check(ScenarioContext c,int who,int index = -1)
    {
        var cfg = uwsettings.instance;
        var path = cfg.modelpath;
        var original = cfg.enhancements.crittermodels;
        var o = UWTileMap.current_tilemap.LevelObjects.FirstOrDefault(x => x != null && (index < 0 || x.index == index) && x.npc_whoami==who && x.item_id==item && x.instance is npc);
        if (o == null) { problem = $"{fighter} absent on level {playerdat.dungeon_level}"; return; }
        string folder = Body == "CR31" && level == 57 ? "warrior" : who.ToString();
        if (Body == "CR32" && who is 0 or 102 or 106) folder = "ochre";
        var actor = (npc)o.instance;
        var frame = o.AnimationFrame;
        var goal = o.npc_goal;
        try
        {
            cfg.modelpath=Pack;
            foreach (var mode in new[]{"model","voxel"})
            {
                cfg.enhancements.crittermodels=mode;
                if (Body == "CR33" && level is 1 or 17)
                {
                    var (peerId, peerIndex) = who switch { 42 => (44, 251), 44 => (42, 254), 138 => (137, 245), _ => (138, 216) };
                    var peer = UWTileMap.current_tilemap.LevelObjects[peerIndex];
                    if (peer == null || peer.npc_whoami != peerId || peer.instance is not npc sibling)
                        problem ??= $"Missing CR33 peer {peerId} on level {level}";
                    else
                    {
                        npc.RedrawAnimation(peer);
                        var visual = sibling.sprite.GetParent().GetChildren().OfType<Node3D>()
                            .FirstOrDefault(n => n.HasMethod("show_frame") && n.Visible);
                        var peerFile = System.IO.Path.Combine(Pack, "uw2", "CR33", peerId.ToString(),
                            mode == "model" ? "0-smooth.glb" : "motion.vox");
                        if (System.IO.File.Exists(peerFile))
                        {
                            if (sibling.sprite.Visible || visual == null ||
                                visual.Get("binding").AsGodotArray()[0].AsString() != mode ||
                                !visual.Get("binding").AsGodotArray()[1].AsString().EndsWith("/CR33/" + peerId))
                                problem ??= $"Wrong {mode} binding for CR33 peer {peerId}";
                        }
                        else if (!sibling.sprite.Visible || visual != null)
                            problem ??= $"Missing CR33 peer {peerId} pack did not fall back to sprite";
                        c.Note($"{mode} CR33 peer {peerId} index {peerIndex} sprite={sibling.sprite.Visible}");
                    }
                }
                if (Body == "CR32" && level is 1 or 12 or 17)
                {
                    if (level == 1 && o.index != (who switch { 131 => 228, 140 => 232, _ => 246 })) problem ??= $"Unexpected {fighter} record {o.index}";
                    var peers = level == 17 ? new[] { 43, 52, 56, 57 } : level == 12 ? new[] { 7, 8 } : new[] { 131, 140, 143 };
                    foreach (int id in peers.Where(id => id != who))
                    {
                        var peer = UWTileMap.current_tilemap.LevelObjects.FirstOrDefault(x =>
                            x != null && x.item_id == item && x.npc_whoami == id && x.instance is npc);
                        if (peer == null) { problem ??= $"Missing CR32 peer {id}"; continue; }
                        npc.RedrawAnimation(peer);
                        var sibling = (npc)peer.instance;
                        if (!sibling.sprite.Visible && !sibling.sprite.GetParent().GetChildren().OfType<Node3D>()
                            .Any(n => n.Visible && n.HasMethod("show_frame") &&
                                n.Get("binding").AsGodotArray()[1].AsString().EndsWith("/CR32/" + id)))
                            problem ??= $"Wrong model for CR32 peer {id}";
                        c.Note($"{mode} CR32 peer {id} sprite={sibling.sprite.Visible}");
                    }
                }
                if (Body == "CR31" && level == 1)
                {
                    int peer = who == 135 ? 168 : 135;
                    var others = UWTileMap.current_tilemap.LevelObjects
                        .Where(x => x != null && x.instance is npc &&
                            ((x.item_id == 120 && x.npc_whoami == 149) ||
                             (x.item_id == (peer == 135 ? 120 : 123) && x.npc_whoami == peer))).ToArray();
                    if (others.Count(x => x.npc_whoami == 149) != 2 || !others.Any(x => x.npc_whoami == peer))
                        problem ??= "Missing CR31 guards or companion";
                    foreach (var other in others)
                    {
                        npc.RedrawAnimation(other);
                        var sibling = (npc)other.instance;
                        var model = sibling.sprite.GetParent().GetChildren().OfType<Node3D>()
                            .FirstOrDefault(n => n.HasMethod("show_frame") && n.Visible);
                        bool guardTest = who == 149 && other.npc_whoami == 149;
                        if ((guardTest && sibling.sprite.Visible) || (!sibling.sprite.Visible && (model == null ||
                            model.Get("binding").AsGodotArray()[0].AsString() != mode ||
                            !model.Get("binding").AsGodotArray()[1].AsString().EndsWith("/CR31/" + other.npc_whoami))))
                            problem ??= $"{fighter} replaced another CR31 actor at {other.index}";
                    }
                    c.Note($"{mode} checked {others.Length} other CR31 actors");
                }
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
                if (Body == "CR16" && level == 50)
                {
                    var ghosts = UWTileMap.current_tilemap.LevelObjects
                        .Where(x => x != null && x.index != o.index && (x.item_id == 85 || x.item_id == 98 || x.item_id == 102) && x.instance is npc)
                        .ToArray();
                    foreach (int id in new[] {24, 25, 26, 28})
                        if (id != who && !ghosts.Any(x => x.npc_whoami == id)) problem ??= $"Missing ghost {id}";
                    foreach (var ghost in ghosts)
                    {
                        npc.RedrawAnimation(ghost);
                        var otherGhost = (npc)ghost.instance;
                        var visual = otherGhost.sprite.GetParent().GetChildren().OfType<Node3D>()
                            .FirstOrDefault(n => n.HasMethod("show_frame") && n.Visible);
                        int peerWho = ghost.npc_whoami;
                        int expectedIndex = peerWho switch { 24 => 253, 25 => 251, 26 => 255, 28 => 254, _ => -1 };
                        var otherFolder = System.IO.Path.Combine(Pack, "uw2", "CR16", peerWho.ToString());
                        if (ghost.index == expectedIndex &&
                            System.IO.File.Exists(System.IO.Path.Combine(otherFolder, mode == "model" ? "0-smooth.glb" : "motion.vox")))
                        {
                            if (otherGhost.sprite.Visible || visual == null ||
                                visual.Get("binding").AsGodotArray()[0].AsString() != mode ||
                                visual.Get("binding").AsGodotArray()[1].AsString() != otherFolder ||
                                visual.Get("binding").AsGodotArray()[2].AsInt32() != ghost.index)
                                problem ??= $"Wrong ghost binding for {peerWho}";
                            c.Note($"{mode} checked peer {peerWho} index {ghost.index}");
                        }
                        else if (!otherGhost.sprite.Visible || visual != null)
                            problem ??= $"Ghost {ghost.index} lost its sprite";
                    }
                    c.Note($"{mode} checked {ghosts.Length} other ghosts");
                }
                int[] lengths = Body switch
                {
                    "CR25" => new[] {6,6,4,4,4,4,4,6},
                    "CR22" => new[] {4,4,4,4,4,4,4,4},
                    "CR20" => new[] {6,6,6,5,5,6,6,6},
                    "CR36" => new[] {4,6,4,6,6,6,5,6},
                    "CR05" => new[] {4,6,6,6,6,6,6,6},
                    "CR16" => new[] {4,4,4,4,4,4,4,4},
                    "CR26" => new[] {5,5,5,5,5,5,5,5},
                    "CR27" or "CR32" or "CR33" => new[] {6,6,6,6,6,6,6,6},
                    _ => new[] {6,6,6,6,6,6,6,5}
                };
                int count=0;
                for (int seq=0;seq<8;seq++)
                {
                    for (short f=0;f<lengths[seq];f++)
                    {
                        actor.SetAnimSprite(seq,f,0);
                        var node=actor.sprite.GetParent().GetChildren().OfType<Node3D>().FirstOrDefault(n=>n.HasMethod("show_frame") && n.Visible);
                        if (actor.sprite.Visible || node==null || node.Get("binding").AsGodotArray()[0].AsString()!=mode || !node.Get("binding").AsGodotArray()[1].AsString().EndsWith("/"+Body+"/"+folder) || node.Get("current_sequence").AsInt32()!=seq || node.Get("current_frame").AsInt32()!=f)
                        { problem ??= $"{mode} sequence {seq} frame {f} failed, sprite={actor.sprite.Visible}, actual={o.AnimationFrame}"; }
                        else count++;
                    }
                    await c.Frames(1);
                }
                c.Note($"{mode} {fighter} {who} index {o.index} frames {count}/{lengths.Sum()}");
                if (Body == "CR36" && problem == null)
                {
                    var visual = actor.sprite.GetParent().GetChildren().OfType<Node3D>()
                        .Single(n => n.Visible && n.HasMethod("show_frame"));
                    string Pose()
                    {
                        if (mode == "voxel") return visual.Get("last_sample").AsInt32().ToString();
                        var rig = (Skeleton3D)visual.FindChildren("*", "Skeleton3D", true, false).Single();
                        var bones = Enumerable.Range(0, rig.GetBoneCount()).Select(i => rig.GetBonePose(i).ToString());
                        var parts = visual.FindChildren("*", "MeshInstance3D", true, false).OfType<Node3D>()
                            .Select(part => part.Transform.ToString());
                        return string.Join("|", bones.Concat(parts));
                    }
                    var starts = new string[lengths.Length];
                    for (int target = 0; target < lengths.Length; target++)
                    {
                        actor.SetAnimSprite(target, 0, 6);
                        starts[target] = Pose();
                    }
                    int changes = 0;
                    for (int source = 0; source < lengths.Length; source++)
                    for (int target = 0; target < lengths.Length; target++)
                    {
                        if (source == target) continue;
                        actor.SetAnimSprite(source, (short)(lengths[source] / 2), 6);
                        actor.SetAnimSprite(target, 0, 6);
                        if (actor.sprite.Visible || !visual.Visible || visual.Get("current_sequence").AsInt32() != target ||
                            visual.Get("current_frame").AsInt32() != 0 || Pose() != starts[target])
                            problem ??= $"{mode} {fighter} pose mismatch {source} -> {target}";
                        else changes++;
                    }
                    c.Note($"{mode} {fighter} transitions {changes}/56");
                }
                if (Body is "CR05" or "CR20" or "CR22" or "CR36")
                {
                    var savedWho = o.npc_whoami;
                    try
                    {
                        o.npc_whoami = 0;
                        npc.RedrawAnimation(o);
                        if (!actor.sprite.Visible) problem ??= $"{fighter} leaked to unnamed creature";
                    }
                    finally { o.npc_whoami = savedWho; }
                    actor.SetAnimSprite(0,0,0);
                    if (actor.sprite.Visible) problem ??= $"{fighter} idle recovery failed";
                }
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
