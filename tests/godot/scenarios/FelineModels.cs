using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Underworld.Scenarios;

public sealed class FelineModels : Scenario
{
    public override string Name => "feline-models";
    public override string[] Games => new[] { "uw2" };
    public override string Cites => "UW2 CR12 Snow Cats and Trilkhun, CR.AN and active LEV.ARK placements";
    string problem;
    public override Task Setup(ScenarioContext c) => Task.CompletedTask;

    public override async Task Act(ScenarioContext c)
    {
        var cfg = uwsettings.instance;
        var original = cfg.enhancements.crittermodels;
        var path = cfg.modelpath;
        try
        {
            cfg.modelpath = OS.GetEnvironment("FELINE_PACK");
            const string body = "CR12";
            foreach (var (level, item, sharedFolder, indices) in new[]
            {
                (17, 87, "1", new[]{248,250,247,220,221,222,223,245}),
                (25, 81, "0", new[]{247}),
                (26, 81, "0", new[]{242})
            })
            {
                cfg.enhancements.crittermodels = "sprite";
                if (playerdat.dungeon_level != level)
                {
                    Teleportation.CodeToRunOnTeleport = () => { };
                    Teleportation.Teleport(0, 63, 63, (byte)level, 0);
                    Teleportation.HandleTeleportation();
                    await c.Frames(3);
                }
                if (playerdat.dungeon_level != level) { problem = $"Could not enter {level}, reached {playerdat.dungeon_level}"; return; }
                var lengths = new[]{4,6,5,5,5,5,5,5};
                foreach (var mode in new[]{"model","voxel"})
                {
                    cfg.enhancements.crittermodels = mode;
                    foreach (var index in indices)
                    {
                        var obj = UWTileMap.current_tilemap.LevelObjects[index];
                        if (obj?.item_id != item || obj.instance is not npc actor)
                        { problem = $"Missing feline {level}/{index} item={obj?.item_id} instance={obj?.instance?.GetType().Name}"; return; }
                        var saved = obj.AnimationFrame;
                        string character = item == 81 ? "Snow Cat" : index switch
                        {
                            248 => "Blackie", 250 => "Josie", 247 => "Beauty", _ => "Trilkhun"
                        };
                        int who = item == 81 ? 0 : index switch { 248 => 53, 250 => 54, 247 => 55, _ => 59 };
                        if (obj.npc_whoami != who) { problem = $"Wrong identity at {level}/{index}"; return; }
                        var expected = sharedFolder;
                        if (who is 53 or 54 or 55)
                        {
                            var folder = System.IO.Path.Combine(cfg.modelpath, "uw2", body, who.ToString());
                            bool Has(string file) => System.IO.File.Exists(System.IO.Path.Combine(folder, file));
                            if (Has("colours.lut") && (mode == "model" ? Has("0-smooth.glb") :
                                Has("motion.vox") && Has("model-palettes.json"))) expected = who.ToString();
                        }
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
                        {
                            // Enter every clip from every other clip, including interrupted attacks.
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
                                if (seq < 0 || seq >= lengths.Length || frame < 0 || frame >= lengths[seq]) return false;
                                float phase = (float)frame / (lengths[seq] - (seq >= 3 ? 1 : 0));
                                if (visual == null || !Mathf.IsEqualApprox(visual.Position.Y - .59f * visual.Scale.Y, .12f) || actor.sprite.Visible || Model() != visual ||
                                    visual.Get("current_sequence").AsInt32() != seq ||
                                    visual.Get("current_frame").AsInt32() != frame ||
                                    !visual.Get("binding").AsGodotArray()[1].AsString().EndsWith("/"+body+"/"+expected) ||
                                    visual.Get("binding").AsGodotArray()[2].AsInt32() != index) return false;
                                if (mode == "voxel")
                                {
                                    int offset = visual.Get("last_sample").AsInt32();
                                    var offsets = visual.Get("offsets").AsGodotDictionary();
                                    var frames = offsets[clips[seq]].AsGodotArray();
                                    int span = seq == 1 || seq == 7 ? 24 : 16;
                                    if (frames.Count != span + (seq < 3 ? 0 : 1) ||
                                        offset != frames[Mathf.RoundToInt(phase * span)].AsInt32()) return false;
                                    var iris = visual.Get("palette").AsGodotArray()[8].AsColor();
                                    if ((item == 81 ? iris.B <= iris.G : iris.G <= iris.B)) return false;
                                    if (record) samples[slot] = offset;
                                    return offset == samples[slot];
                                }
                                var skeleton = visual.FindChildren("*","Skeleton3D",true,false).OfType<Skeleton3D>().Single();
                                var player = visual.Get("player").As<AnimationPlayer>();
                                if (player.AssignedAnimation != clips[seq] || Mathf.Abs(player.CurrentAnimationPosition - phase * player.CurrentAnimationLength) > .001 ||
                                    skeleton.FindBone("ForeRPawPad") < 0 || skeleton.FindBone("ForeLPawPad") < 0) return false;
                                var current = Enumerable.Range(0,skeleton.GetBoneCount()).Select(skeleton.GetBonePose).ToArray();
                                if (record) poses[slot] = current;
                                return current.Length == 29 && current.Select((t,i) => t.IsEqualApprox(poses[slot][i])).All(equal => equal);
                            }
                            for (int seq = 0; seq < 8; seq++)
                            for (short frame = 0; frame < lengths[seq]; frame++)
                            {
                                actor.SetAnimSprite(seq,frame,0);
                                if (!Matches(seq,frame,true)) { problem = $"{character} {mode} baseline {seq}"; return; }
                            }
                            // Check completed landings and recovery separately from mid-attack interruptions.
                            foreach (int next in new[]{0,1,2})
                            {
                                actor.SetAnimSprite(3,4,0);
                                if (!Matches(3,4,false)) { problem = $"Landing {level}/{index}"; return; }
                                actor.SetAnimSprite(next,0,0);
                                if (!Matches(next,0,false)) { problem = $"Landing recovery {level}/{index}"; return; }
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
                                    actor.SetAnimSprite(from,(short)(from is >= 3 and <= 6 ? 2 : lengths[from]-1),0);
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
                            c.Note($"{character} {mode} level {level} index {index} CR12/{expected} landings 3/3 transitions {changes}/56, AI redirects on next tick {redirected}");
                        }
                        var goal = obj.npc_goal;
                        obj.npc_goal = (byte)npc.npc_goals.npc_goal_petrified;
                        npc.RedrawAnimation(obj);
                        obj.npc_goal = goal;
                        if (!actor.sprite.Visible) { problem = $"Petrified fallback failed {index}"; return; }
                        obj.AnimationFrame = saved;
                        cfg.modelpath += "/absent";
                        npc.RedrawAnimation(obj);
                        cfg.modelpath = OS.GetEnvironment("FELINE_PACK");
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
