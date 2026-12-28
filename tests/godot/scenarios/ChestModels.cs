using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Underworld.Scenarios;

public sealed class ChestModels : Scenario
{
    public override string Name => "chest-models";
    public override string[] Games => new[] { "uw2" };
    public override string Cites => "container.Use, SpillWorldContainer, ItemModel";
    string problem;
    public override Task Setup(ScenarioContext c) => Task.CompletedTask;
    public override async Task Act(ScenarioContext c)
    {
        var cfg = uwsettings.instance;
        var original = cfg.enhancements.itemmodels;
        var path = cfg.modelpath;
        var player = playerdat.playerObject;
        try
        {
            cfg.modelpath = OS.GetEnvironment("AUDIT_PACK");
            foreach (var mode in new[] { "model", "voxel", "off" })
            {
                cfg.enhancements.itemmodels = mode;
                var obj = BatchB.SpawnStatic(138, player.tileX, player.tileY);
                if (obj == null) { problem = "No free static slot"; return; }
                try
                {
                    float height = 0;
                    foreach (int id in new[] { 138, 139 })
                    {
                        if (id == 139)
                        {
                            container.Use(obj, true);
                            var node = obj.instance.uwnode;
                            var hinge = node.GetNodeOrNull<Node3D>("CofferOpening/Hinge");
                            if ((hinge == null) != (mode == "off"))
                            { problem = $"Wrong hinge presence {mode}"; return; }
                            if (hinge != null)
                            {
                                var still = node.GetNode<Node3D>("model");
                                var leaf = hinge.GetNode<Node3D>("model");
                                var tip = new Vector3(0, .164f, .077f);
                                bool raised = false, behind = false;
                                if (still.Visible || !(hinge.Transform * leaf.Transform).IsEqualApprox(Transform3D.Identity))
                                { problem = $"Bad closed pose {mode}"; return; }
                                for (int i = 0; i < 600 && !still.Visible; i++)
                                {
                                    var point = hinge.Transform * leaf.Transform * tip;
                                    raised |= point.Y > .30f;
                                    behind |= raised && point.Z < -.21f;
                                    if (point.Y < -.001f || (point.Y < .155f && point.Z > -.077f))
                                    { problem = $"Lid clips {mode} {point}"; return; }
                                    await c.Frames(1);
                                }
                                await c.Frames(2);
                                if (!raised || !behind || !still.Visible || node.HasNode("CofferOpening"))
                                { problem = $"Incomplete swing {mode} {raised} {behind} {still.Visible}"; return; }
                                c.Note($"{mode} hinge cleared top and rear, restored open mesh");
                            }
                        }
                        await c.Frames(2);
                        var parent = obj.instance.uwnode;
                        var model = parent.GetNodeOrNull<Node3D>("model");
                        bool sprite = parent.GetChildren().OfType<MeshInstance3D>().Any(m => m.Mesh is QuadMesh);
                        if (obj.item_id != id || (model == null) != (mode == "off") || sprite != (mode == "off"))
                        { problem = $"Wrong chest state {mode} {id} got {obj.item_id}"; return; }
                        if (model == null) continue;
                        var mesh = model.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Single();
                        var mat = (ShaderMaterial)mesh.MaterialOverride;
                        var box = mesh.GetAabb();
                        if (box.Size.X > 0.161f || box.Size.Z > 0.18f || (id == 139 && box.Size.Y >= height) || Mathf.Abs(box.Position.Y) > 0.001f ||
                            mat.GetShaderParameter("slot_from_vertex").AsBool() != (mode == "voxel") ||
                            (mode == "model" && mat.GetShaderParameter("slot_texture").AsGodotObject() == null) ||
                            mat.GetShaderParameter("objectindex_lowerbytes").AsInt32() != (obj.index & 255) ||
                            mat.GetShaderParameter("objectindex_upperbytes").AsInt32() != (obj.index >> 8))
                        { problem = $"bounds or material mismatch {mode} {id} {box}"; return; }
                        height = box.Size.Y;
                        c.Note($"{mode} {id} {box}");
                    }
                }
                finally { ObjectRemover.RemoveObjectAndContentsFromTile(obj); }
            }
        }
        finally { cfg.enhancements.itemmodels = original; cfg.modelpath = path; }
    }
    public override string Assert(ScenarioContext c) => problem;
}
