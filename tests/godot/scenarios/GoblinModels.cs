using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Underworld.Scenarios;

public sealed class GoblinModels : Scenario
{
    public override string Name => "goblin-models";
    public override string[] Games => new[] { "uw2" };
    public override string Cites => "UW2 CR06 and CR07 goblins, palette zero";
    string problem;
    public override Task Setup(ScenarioContext c) => Task.CompletedTask;

    public override async Task Act(ScenarioContext c)
    {
        var cfg = uwsettings.instance;
        var original = cfg.enhancements.crittermodels;
        var path = cfg.modelpath;
        try
        {
            cfg.modelpath = OS.GetEnvironment("GOBLIN_PACK");
            foreach (var (archiveLevel, item, body, indices) in new[]
            {
                (3, 73, "CR06", new[]{223,222,227}),
                (9, 74, "CR07", new[]{251,252,254,255,250,253}),
                (10, 73, "CR06", new[]{255}),
                (10, 74, "CR07", new[]{251,250,253,254,252}),
                (11, 74, "CR07", new[]{251}),
                (12, 73, "CR06", new[]{255}),
                (12, 74, "CR07", new[]{252,253,254}),
                (13, 74, "CR07", new[]{253,254}),
                (14, 74, "CR07", new[]{252,253,254,255,251}),
                (15, 73, "CR06", new[]{250}),
                (56, 74, "CR07", new[]{242}),
                (64, 74, "CR07", new[]{241})
            })
            {
                int level = archiveLevel + 1;
                if (OS.GetEnvironment("MILENUS_ONLY") == "1" && level != 16) continue;
                cfg.enhancements.crittermodels = "sprite";
                if (playerdat.dungeon_level != level)
                {
                    Teleportation.CodeToRunOnTeleport = () => { };
                    Teleportation.Teleport(0, 63, 63, (byte)level, 0);
                    Teleportation.HandleTeleportation();
                    await c.Frames(3);
                }
                if (playerdat.dungeon_level != level) { problem = $"Could not enter {level}, reached {playerdat.dungeon_level}"; return; }
                var lengths = item == 73 ? new[]{4,6,4,7,7,7,7,6} : new[]{4,6,4,7,6,6,6,6};
                foreach (var mode in new[]{"model","voxel"})
                {
                    cfg.enhancements.crittermodels = mode;
                    foreach (var index in indices)
                    {
                        var obj = UWTileMap.current_tilemap.LevelObjects[index];
                        if (obj?.item_id != item || obj.instance is not npc actor)
                        { problem = $"Missing goblin {level}/{index} item={obj?.item_id} instance={obj?.instance?.GetType().Name}"; return; }
                        var saved = obj.AnimationFrame;
                        int identity = (level, index) switch
                        {
                            (16, 250) => 16, (4, 222) => 146, (4, 227) => 147,
                            (14, 253) => 3, (11, 251) => 11, (12, 251) => 17,
                            _ => 0
                        };
                        string character = identity switch
                        {
                            16 => "Milenus", 146 => "The Dripper", 147 => "Rogwump",
                            3 => "Borne", 11 => "Freemis", 17 => "Janar",
                            _ => "Shared goblin"
                        };
                        if (identity != 0 && obj.npc_whoami != identity)
                        { problem = $"{character} has identity {obj.npc_whoami}"; return; }
                        var folder = System.IO.Path.Combine(cfg.modelpath, "uw2", body, identity.ToString());
                        bool Has(string file) => System.IO.File.Exists(System.IO.Path.Combine(folder, file));
                        bool named = identity != 0 && Has("colours.lut") &&
                            (mode == "model" ? Has("0-smooth.glb") : Has("motion.vox") && Has("model-palettes.json"));
                        string expected = named ? identity.ToString() : "0";
                        if (identity != 0) c.Note($"{character} {mode} expected {body}/{expected}");
                        for (int seq=0; seq<8; seq++)
                        for (short f=0; f<lengths[seq]; f++)
                        {
                            actor.SetAnimSprite(seq,f,0);
                            var node = actor.sprite.GetParent().GetChildren().OfType<Node3D>()
                                .FirstOrDefault(n => n.HasMethod("show_frame") && n.Visible);
                            if (actor.sprite.Visible || node == null ||
                                node.Get("binding").AsGodotArray()[0].AsString() != mode ||
                                !node.Get("binding").AsGodotArray()[1].AsString().EndsWith("/"+body+"/"+expected) ||
                                node.Get("current_sequence").AsInt32()!=seq || node.Get("current_frame").AsInt32()!=f)
                            { problem = $"{level}/{index} {mode} failed at {seq}/{f}"; return; }
                        }
                        actor.SetAnimSprite(0,0,0);
                        if (actor.sprite.Visible) { problem = $"Idle recovery failed {index}"; return; }
                        if (named)
                        {
                            // Enter every clip from every other clip, including interrupted swings.
                            // Compare the actual skeleton or voxel offset with the reference pose for the frame selected by the game.
                            var poses = new Transform3D[64][];
                            var samples = new int[64];
                            var clips = new[]{"idle","walking","idle_combat","attack_bash","attack_slash","attack_stab","attack_secondary","death"};
                            Node3D Model() => actor.sprite.GetParent().GetChildren().OfType<Node3D>()
                                .FirstOrDefault(n => n.HasMethod("show_frame") && n.Visible);
                            var visual = Model();
                            bool Matches(int seq, int frame, bool record)
                            {
                                int slot = seq*8 + frame;
                                if (visual == null || actor.sprite.Visible || Model() != visual ||
                                    visual.Get("current_sequence").AsInt32() != seq ||
                                    visual.Get("current_frame").AsInt32() != frame ||
                                    !visual.Get("binding").AsGodotArray()[1].AsString().EndsWith("/"+body+"/"+expected) ||
                                    visual.Get("binding").AsGodotArray()[2].AsInt32() != index) return false;
                                if (mode == "voxel")
                                {
                                    int offset = visual.Get("last_sample").AsInt32();
                                    var offsets = visual.Get("offsets").AsGodotDictionary();
                                    if (offset != offsets[clips[seq]].AsGodotArray()[frame].AsInt32()) return false;
                                    if (record) samples[slot] = offset;
                                    return offset == samples[slot];
                                }
                                var skeleton = visual.FindChildren("*","Skeleton3D",true,false).OfType<Skeleton3D>().Single();
                                var player = visual.Get("player").As<AnimationPlayer>();
                                if (player.AssignedAnimation != clips[seq] || skeleton.FindBone("Hand.R") < 0) return false;
                                var current = Enumerable.Range(0,skeleton.GetBoneCount()).Select(skeleton.GetBonePose).ToArray();
                                if (record) poses[slot] = current;
                                if (body == "CR07" && skeleton.FindBone("Helmet") < 0) return false;
                                return current.Length == (body == "CR07" ? 29 : 28) && current.Select((t,i) => t.IsEqualApprox(poses[slot][i])).All(equal => equal);
                            }
                            for (int seq = 0; seq < 8; seq++)
                            for (short frame = 0; frame < lengths[seq]; frame++)
                            {
                                actor.SetAnimSprite(seq,frame,0);
                                if (!Matches(seq,frame,true)) { problem = $"{character} {mode} baseline {seq}"; return; }
                            }
                            int changes = 0, redirected = 0;
                            var previousAnimation = obj.npc_animation;
                            try
                            {
                                for (int from = 0; from < 8; from++)
                                for (int to = 0; to < 8; to++)
                                {
                                    if (from == to) continue;
                                    obj.npc_animation = (byte)from;
                                    actor.SetAnimSprite(from,(short)(from is >= 3 and <= 6 ? 3 : lengths[from]-1),0);
                                    if (!Matches(from,obj.AnimationFrame,false)) { problem = $"{mode} source pose {from}"; return; }
                                    // The AI removes the NPC on the tick after its last death frame.
                                    // Check that terminal pose immediately, then reuse the visual.
                                    if (from != 7) await c.Frames(1);

                                    obj.npc_animation = (byte)to;
                                    actor.SetAnimSprite(to,0,0);
                                    if (!Matches(to,0,false)) { problem = $"{character} {mode} failed switching {from} to {to}"; return; }
                                    await c.Frames(1);
                                    // AI may choose another action during this physics tick.
                                    if (obj.npc_animation != to) redirected++;
                                    if (!Matches(obj.npc_animation,obj.AnimationFrame,false)) { problem = $"{character} {mode} after tick {from} to {to}, actual {visual.Get("current_sequence")}/{visual.Get("current_frame")} obj {obj.npc_animation}/{obj.AnimationFrame}"; return; }
                                    changes++;
                                }
                            }
                            finally { obj.npc_animation = previousAnimation; }
                            c.Note($"{character} {mode} level {level} index {index} transitions {changes}/56, AI redirects on next tick {redirected}");
                        }
                        var goal = obj.npc_goal;
                        obj.npc_goal = (byte)npc.npc_goals.npc_goal_petrified;
                        npc.RedrawAnimation(obj);
                        obj.npc_goal = goal;
                        if (!actor.sprite.Visible) { problem = $"Petrified fallback failed {index}"; return; }
                        obj.AnimationFrame = saved;
                        cfg.modelpath += "/absent";
                        npc.RedrawAnimation(obj);
                        cfg.modelpath = OS.GetEnvironment("GOBLIN_PACK");
                        if (!actor.sprite.Visible) { problem = $"Missing pack hid {index}"; return; }
                    }
                    c.Note($"Level {level} {mode} {indices.Length} {body} placements x {lengths.Sum()} frames");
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
