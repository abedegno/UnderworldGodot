using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Underworld.Scenarios;

public sealed class LanternModels : Scenario
{
    public override string Name => "lantern-models";
    public override string[] Games => new[] { "uw2" };
    public override string Cites => "ItemModel, ObjectCreator.CreateSprite, UW2 lantern icons 144 and 148";
    string problem;
    public override Task Setup(ScenarioContext c) => Task.CompletedTask;
    public override async Task Act(ScenarioContext c)
    {
        var cfg = uwsettings.instance;
        var original = cfg.enhancements.itemmodels;
        var path = cfg.modelpath;
        var player = playerdat.playerObject;
        var obj = BatchB.SpawnStatic(144, player.tileX, player.tileY);
        if (obj == null) { problem = "No free static slot"; return; }
        try
        {
            cfg.modelpath = OS.GetEnvironment("AUDIT_PACK");
            foreach (var mode in new[] { "model", "voxel", "off" })
            {
                cfg.enhancements.itemmodels = mode;
                foreach (short id in new short[] { 144, 148, 144, 145 })
                {
                    obj.item_id = id;
                    var bytes = obj.DataBuffer.Skip(obj.PTR).Take(8).ToArray();
                    objectInstance.RedrawFull(obj);
                    await c.Frames(2);
                    var parent = obj.instance.uwnode;
                    var model = parent.GetNodeOrNull<Node3D>("model");
                    bool sprite = parent.GetChildren().OfType<MeshInstance3D>().Any(m => m.Mesh is QuadMesh);
                    bool expected = mode != "off" && id != 145;
                    if ((model != null) != expected || sprite == expected || !bytes.SequenceEqual(obj.DataBuffer.Skip(obj.PTR).Take(8)))
                    { problem = $"draw or byte mismatch {mode} {id}"; return; }
                    if (!expected) continue;
                    var mi = model.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().Single();
                    var mat = (ShaderMaterial)mi.MaterialOverride;
                    if (mat.GetShaderParameter("slot_from_vertex").AsBool() != (mode == "voxel") ||
                        (mode == "model" && mat.GetShaderParameter("slot_texture").AsGodotObject() == null) ||
                        mat.GetShaderParameter("objectindex_lowerbytes").AsInt32() != (obj.index & 255) ||
                        mat.GetShaderParameter("objectindex_upperbytes").AsInt32() != (obj.index >> 8) ||
                        (mi.Layers & main.LayerObjectInfo) == 0 || Mathf.Abs(mi.GetAabb().Size.Y - 0.32f) > 0.005f)
                    { problem = $"material, height or picking mismatch {mode} {id} {mi.GetAabb()}"; return; }
                    c.Note($"{mode} {id}: {mi.GetAabb()}");
                }
            }
        }
        finally
        {
            ObjectRemover.RemoveObjectAndContentsFromTile(obj);
            cfg.enhancements.itemmodels = original;
            cfg.modelpath = path;
        }
    }
    public override string Assert(ScenarioContext c) => problem;
}
