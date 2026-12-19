extends Node3D

# CR37 uses its sequence as a subject selector. Never fall back to another subject.
static func select(page:int,item:int,palette:int,goal:int,seq:int)->String:
    if page!=31 or goal!=11: return ""
    if item==124 and palette==0:
        if seq==0: return "skull"
        if seq==1: return "hound"
        if seq==2: return "mouth"
        if seq==3: return "spiral"
        if seq==6: return "bare"
        if seq==7: return "eye"
    if item==125 and palette==1 and seq==4: return "fish"
    if item==125 and palette==1 and seq==5: return "lightning"
    return ""

var subject=""
var pulse_materials:Array=[]
func rigid()->bool:
    return subject in ["bare","eye"]
var elapsed=0.0
var voxel:MultiMeshInstance3D
# Only live actors own the MultiMeshes. Keep weak references across level changes.
class PoseBank:
    extends RefCounted
    var frames:Array=[]
static var cached_poses:Dictionary={}
var pose_bank:PoseBank
var poses:Array=[]
var player:AnimationPlayer
var branches:Array=[]
var binding:Array=[]
var ready_to_draw=false
var last_pose=-1
var follow_camera=true
var random=RandomNumberGenerator.new()

func setup(kind:String,mode:String,folder:String,seed_id:int)->bool:
    subject=kind
    random.seed=3737+seed_id
    if mode!="model" and mode!="voxel": return false
    if subject in ["skull","hound","fish","mouth","bare","eye"]:
        if subject!="skull": folder=folder.path_join(subject)
        if mode=="voxel":
            if not load_vox(folder): return false
        else:
            var path=folder.path_join("0-smooth.glb")
            if not FileAccess.file_exists(path): return false
            var doc=GLTFDocument.new()
            var state=GLTFState.new()
            if doc.append_from_file(path,state)!=OK: return false
            var scene=doc.generate_scene(state)
            if not scene: return false
            add_child(scene)
            var players=scene.find_children("*","AnimationPlayer",true,false)
            if not rigid():
                if players.is_empty(): return false
                player=players[0]
                if not player.has_animation("idle"): return false
                player.play("idle")
                player.pause()
            for mesh in scene.find_children("*","MeshInstance3D",true,false):
                var mat=mesh.mesh.surface_get_material(0)
                if mat is BaseMaterial3D: mat.shading_mode=BaseMaterial3D.SHADING_MODE_UNSHADED
        if subject=="hound":
            get_child(0).rotation_degrees.y=38.0
    elif subject=="spiral":
        var path=PackedVector3Array()
        for i in range(241):
            var u=i/240.0
            var angle=u*TAU*2.85
            var r=.045+.89*u
            path.append(Vector3(r*cos(angle),r*sin(angle),.17*sin(angle*1.35)*u))
        bands(path,.026,[Color("ef5523"),Color("ff9c43"),Color("ffcd72")])
    elif subject=="lightning":
        for i in range(7):
            var group=Node3D.new()
            add_child(group)
            branches.append(group)
            var trunk=bolt(Vector3(.13,1,0),Vector3(-.06,-1,0),.25,5)
            bands(trunk,.027,[Color("4153ff"),Color("73baff"),Color("f2fdff")],group)
            for n in range(8):
                var start=trunk[3+n*3]
                var side=1 if n%2==0 else -1
                var tip=start+Vector3(side*random.randf_range(.24,.66),random.randf_range(-.44,.07),random.randf_range(-.24,.24))
                var fork=bolt(start,tip,.14,4)
                bands(fork,.011,[Color("454fff"),Color("657dff"),Color("b6ecff")],group)
                var twig=bolt(fork[8],fork[8]+Vector3(.15*side,-.2,.04),.054,3)
                bands(twig,.005,[Color("3935ff"),Color("6876ff"),Color("95bfff")],group)
    else: return false
    if subject=="bare":
        if voxel:
            voxel.material_override=poses[0].mesh.material.duplicate()
            pulse_materials.append(voxel.material_override)
        else:
            for part in find_children("*","MeshInstance3D",true,false):
                var base=part.mesh.surface_get_material(0)
                if base.albedo_texture: pulse_materials.append(base)
    sample_pose(0)
    return true

func bolt(a:Vector3,b:Vector3,width:float,steps:int)->PackedVector3Array:
    var path=PackedVector3Array([a,b])
    for step in range(steps):
        var more=PackedVector3Array([a])
        for i in range(path.size()-1):
            var mid=(path[i]+path[i+1])*.5
            more.append(mid+Vector3(random.randf_range(-width,width),random.randf_range(-width,width)*.38,random.randf_range(-width,width)*.4))
            more.append(path[i+1])
        path=more
        width*=.57
    return path

func bands(path:PackedVector3Array,width:float,colors:Array,parent:Node3D=null):
    # Soft additive edges and a narrow opaque core on a continuous strip.
    var st=SurfaceTool.new()
    st.begin(Mesh.PRIMITIVE_TRIANGLES)
    var offsets=[-4.0,-1.1,-.44,0,.44,1.1,4.0]
    var alpha=[0,.29,.86,1,.86,.29,0]
    for i in range(path.size()):
        var dir=path[mini(i+1,path.size()-1)]-path[maxi(i-1,0)]
        var normal=Vector3(-dir.y,dir.x,0).normalized()
        var u=float(i)/(path.size()-1)
        var taper=.12+.88*pow(sin(PI*u),.38) if subject=="spiral" else 1-.65*u
        for k in range(7):
            var col=colors[clampi(2-absi(k-3),0,2)]
            col.a=alpha[k]
            st.set_color(col)
            st.add_vertex(path[i]+normal*offsets[k]*width*taper)
            if i and k:
                var j=i*7+k
                for idx in [j-8,j-1,j,j-8,j,j-7]: st.add_index(idx)
    var mesh=MeshInstance3D.new()
    mesh.mesh=st.commit()
    var mat=StandardMaterial3D.new()
    mat.vertex_color_use_as_albedo=true
    mat.shading_mode=BaseMaterial3D.SHADING_MODE_UNSHADED
    mat.transparency=BaseMaterial3D.TRANSPARENCY_ALPHA
    mat.blend_mode=BaseMaterial3D.BLEND_MODE_ADD
    mat.cull_mode=BaseMaterial3D.CULL_DISABLED
    mesh.material_override=mat
    if parent: parent.add_child(mesh)
    else: add_child(mesh)

func load_vox(folder:String)->bool:
    var path=folder.path_join("motion.vox")
    var palpath=folder.path_join("model-palettes.json")
    if not FileAccess.file_exists(path) or not FileAccess.file_exists(palpath): return false
    var cache_key=[path,FileAccess.get_modified_time(path),FileAccess.get_modified_time(palpath)]
    if cached_poses.has(cache_key):
        pose_bank=cached_poses[cache_key].get_ref()
    if pose_bank!=null:
        poses=pose_bank.frames
        voxel=MultiMeshInstance3D.new()
        add_child(voxel)
        return true
    var b=FileAccess.get_file_as_bytes(path)
    var palettes=JSON.parse_string(FileAccess.get_file_as_string(palpath))
    if not palettes is Array or palettes.is_empty() or not palettes[0] is Array or palettes[0].size()!=32: return false
    var pal=palettes[0]
    for rgb in pal:
        if not rgb is Array or rgb.size()!=3: return false
    if b.size()<22 or b.slice(0,5)!=PackedByteArray([85,87,86,88,1]) or b[15]<1 or b[16]!=4 or b.slice(17,21).get_string_from_ascii()!="idle" or b[21]!=(1 if rigid() else 18 if subject=="skull" else 32): return false
    var size=b.decode_float(5)
    if not is_finite(size) or size<=0 or size>.1: return false
    var origin=Vector3(b.decode_s16(9),b.decode_s16(11),b.decode_s16(13))+Vector3.ONE*.5
    var box=BoxMesh.new()
    box.size=Vector3.ONE*size
    var mat=StandardMaterial3D.new()
    mat.vertex_color_use_as_albedo=true
    mat.vertex_color_is_srgb=true
    mat.shading_mode=BaseMaterial3D.SHADING_MODE_UNSHADED
    box.material=mat
    var cursor=22
    for frame in range(b[21]):
        if cursor+4>b.size(): return false
        var count=b.decode_u32(cursor)
        cursor+=4
        if count<1 or count>(65000 if rigid() else 30000) or cursor+count*4>b.size(): return false
        var mm=MultiMesh.new()
        mm.mesh=box
        mm.transform_format=MultiMesh.TRANSFORM_3D
        mm.use_colors=true
        mm.instance_count=count
        for i in range(count):
            var p=Vector3(b[cursor],b[cursor+1],b[cursor+2])
            var slot=b[cursor+3]
            if slot==0 or slot>=32: return false
            var rgb=pal[slot]
            mm.set_instance_transform(i,Transform3D(Basis.IDENTITY,(origin+p)*size))
            mm.set_instance_color(i,Color8(int(rgb[0]),int(rgb[1]),int(rgb[2])))
            cursor+=4
        poses.append(mm)
    pose_bank=PoseBank.new()
    pose_bank.frames=poses
    cached_poses[cache_key]=weakref(pose_bank)
    voxel=MultiMeshInstance3D.new()
    add_child(voxel)
    return true

func sample_pose(t:float):
    if rigid():
        if voxel: voxel.multimesh=poses[0]
        # Four samples per skull pulse, two per eye bob. DOS anchors use 94 px.
        var phase=TAU*t*1.5
        var body=get_child(0)
        if subject=="bare":
            var gain=.778+.222*cos(phase)-.033*pow(sin(phase),2)
            for mat in pulse_materials:
                if mat is ShaderMaterial: mat.set_shader_parameter("gain",gain)
                else: mat.albedo_color=Color(gain,gain,gain)
            body.position=Vector3(pow(maxf(0,-cos(phase)),2),-pow(maxf(0,-sin(phase)),2),0)*2.0/94
        else:
            var lift=.5-.5*cos(2*phase)
            body.position=Vector3(-lift,2*lift,0)*2.0/94
            body.rotation.z=.019*sin(2*phase)
    elif subject=="spiral":
        get_child(0).rotation=Vector3(.18*sin(t*3),.25*cos(t*3),-TAU*t*.63)
    elif subject=="lightning":
        var pose=int(t*11)%7
        if pose!=last_pose:
            for i in range(7): branches[i].visible=i==pose
            last_pose=pose
    elif player: player.seek(fmod(t,player.get_animation("idle").length),true)
    elif voxel: voxel.multimesh=poses[roundi(t*24)%poses.size()]

func _process(delta):
    elapsed+=delta
    sample_pose(elapsed)
    if follow_camera:
        var camera=get_viewport().get_camera_3d()
        if camera: global_basis=camera.global_basis.orthonormalized().scaled(Vector3.ONE*scale.x)

# Re-evaluate on each sprite update, including after a sequence or goal change.
func refresh(page:int,item:int,palette:int,goal:int,seq:int,mode:String,folder:String,seed_id:int)->bool:
    var kind=select(page,item,palette,goal,seq)
    var key=[kind,mode,folder]
    if key!=binding:
        binding=key
        for child in get_children():
            remove_child(child)
            child.queue_free()
        pulse_materials=[]
        player=null
        voxel=null
        pose_bank=null
        poses=[]
        branches=[]
        last_pose=-1
        elapsed=0.0
        ready_to_draw=kind!="" and setup(kind,mode,folder,seed_id)
        visible=ready_to_draw
        set_process(ready_to_draw)
        if ready_to_draw:
            var extent:float={"skull":.50,"hound":.79,"fish":.68,"mouth":.74,"bare":.56,"eye":.56,"spiral":.54,"lightning":.62}[kind]
            scale=Vector3.ONE*extent
            position.y=.12+float(extent)*float({"skull":.68,"hound":.70,"fish":.57,"mouth":.586}.get(kind,1.0))
    return ready_to_draw

# Game cameras expect palette indices and distance. The review uses normal RGB.
var game_materials=false
var colour_map:ImageTexture
func bind_game(page:int,item:int,palette:int,goal:int,seq:int,mode:String,folder:String,object_id:int)->bool:
    var previous=binding
    if not refresh(page,item,palette,goal,seq,mode,folder,object_id): return false
    if previous==binding: return game_materials
    game_materials=false
    var lut_path=folder.path_join("colours.lut")
    var shader=load("res://resources/shaders/void_cr37.gdshader")
    if not shader or not FileAccess.file_exists(lut_path):
        hide()
        return false
    var data=FileAccess.get_file_as_bytes(lut_path)
    if data.size()!=32768:
        hide()
        return false
    colour_map=ImageTexture.create_from_image(Image.create_from_data(1024,32,false,Image.FORMAT_R8,data))
    var material=ShaderMaterial.new()
    material.shader=shader
    material.set_shader_parameter("objectindex_lowerbytes",object_id&255)
    material.set_shader_parameter("objectindex_upperbytes",object_id>>8)
    material.set_shader_parameter("colour_map",colour_map)
    material.set_shader_parameter("effect",subject in ["spiral","lightning"])
    material.set_shader_parameter("textured",player!=null or (rigid() and voxel==null))
    for visual in find_children("*","VisualInstance3D",true,false):
        visual.layers=14
        if (player or rigid()) and visual is MeshInstance3D:
            var surface=visual.mesh.surface_get_material(0)
            if not surface is BaseMaterial3D:
                hide()
                return false
            # Independent mesh materials must not overwrite the body texture.
            var tex=surface.albedo_texture
            if not tex:
                var swatch=Image.create(1,1,false,Image.FORMAT_RGB8)
                swatch.fill(surface.albedo_color)
                tex=ImageTexture.create_from_image(swatch)
            var local_material=material.duplicate()
            local_material.set_shader_parameter("surface_rgb",tex)
            if subject=="bare" and surface.albedo_texture: pulse_materials.append(local_material)
            visual.material_override=local_material
            continue
        if visual is GeometryInstance3D: visual.material_override=material
    if subject=="bare" and voxel: pulse_materials.append(material)
    game_materials=true
    return true
