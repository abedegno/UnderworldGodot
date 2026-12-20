extends Node3D

# UW2 sequence order, independent of GLB clip order.
const CLIPS = ["idle","walking","idle_combat","attack_bash","attack_slash","attack_stab","attack_secondary","death"]
var binding = []
var loaded = false
var player: AnimationPlayer
var cubes: MultiMeshInstance3D
var bytes: PackedByteArray
var palette = []
var offsets = {}
var box: BoxMesh
var origin: Vector3
var cell: float
var current_frame = -1
var current_sequence = -1
var last_sample = -1

func load_voxels(folder: String) -> bool:
    var path = folder.path_join("motion.vox")
    var table = folder.path_join("model-palettes.json")
    if not FileAccess.file_exists(path) or not FileAccess.file_exists(table): return false
    var colors = JSON.parse_string(FileAccess.get_file_as_string(table))
    if not colors is Array or colors.is_empty() or not colors[0] is Array or colors[0].size()!=32: return false
    for rgb in colors[0]:
        if not rgb is Array or rgb.size()!=3: return false
        palette.append(Color8(int(rgb[0]),int(rgb[1]),int(rgb[2])))
    bytes = FileAccess.get_file_as_bytes(path)
    if bytes.size()<16 or bytes.slice(0,5)!=PackedByteArray([85,87,86,88,1]) or bytes[15]!=8: return false
    cell = bytes.decode_float(5)
    if not is_finite(cell) or cell<=0 or cell>.1: return false
    origin = Vector3(bytes.decode_s16(9),bytes.decode_s16(11),bytes.decode_s16(13))+Vector3.ONE*.5
    var cursor = 16
    for i in 8:
        if cursor>=bytes.size(): return false
        var n = bytes[cursor]
        cursor+=1
        if cursor+n>=bytes.size(): return false
        var clip = bytes.slice(cursor,cursor+n).get_string_from_ascii()
        if clip not in CLIPS or offsets.has(clip): return false
        cursor+=n
        var frames = bytes[cursor]
        if frames<1: return false
        cursor+=1
        offsets[clip]=[]
        for f in frames:
            if cursor+4>bytes.size(): return false
            var count = bytes.decode_u32(cursor)
            if count<1 or count>40000: return false
            offsets[clip].append(cursor)
            cursor+=4+4*count
    if cursor!=bytes.size(): return false
    cubes = MultiMeshInstance3D.new()
    box = BoxMesh.new()
    box.size = Vector3.ONE*cell
    add_child(cubes)
    return true

func sample_voxels(cursor: int) -> bool:
    if cursor==last_sample: return true
    var mm = MultiMesh.new()
    mm.mesh=box
    mm.transform_format=MultiMesh.TRANSFORM_3D
    mm.use_colors=true
    mm.instance_count=bytes.decode_u32(cursor)
    var start=cursor+4
    for i in mm.instance_count:
        var pos=Vector3(bytes[start],bytes[start+1],bytes[start+2])
        var slot=bytes[start+3]
        if slot==0 or slot>=32: return false
        mm.set_instance_transform(i,Transform3D(Basis.IDENTITY,(origin+pos)*cell))
        mm.set_instance_color(i,palette[slot])
        start+=4
    cubes.multimesh=mm
    last_sample=cursor
    return true

func setup(mode: String,folder: String,id: int) -> bool:
    var path=folder.path_join("colours.lut")
    if not FileAccess.file_exists(path): return false
    var lut=FileAccess.get_file_as_bytes(path)
    if lut.size()!=32768: return false
    var mat=ShaderMaterial.new()
    var dream=folder.get_file()=="84"
    mat.shader=load("res://resources/shaders/iolo.gdshader" if dream else "res://resources/shaders/void_cr37.gdshader")
    if dream:
        var previous=mat
        for step in range(4):
            var outline=ShaderMaterial.new()
            outline.shader=load("res://resources/shaders/iolo_outline.gdshader")
            if not outline.shader: return false
            outline.set_shader_parameter("shift",Vector2.from_angle(step*PI*.5))
            previous.next_pass=outline
            previous=outline
    if not mat.shader: return false
    mat.set_shader_parameter("colour_map",ImageTexture.create_from_image(Image.create_from_data(1024,32,false,Image.FORMAT_R8,lut)))
    mat.set_shader_parameter("objectindex_lowerbytes",id&255)
    mat.set_shader_parameter("objectindex_upperbytes",id>>8)
    mat.set_shader_parameter("textured",mode=="model")
    if mode=="voxel":
        if not load_voxels(folder): return false
        cubes.layers=14
        cubes.material_override=mat
        return true
    var glb=folder.path_join("0-smooth.glb")
    if not FileAccess.file_exists(glb): return false
    var doc=GLTFDocument.new()
    var state=GLTFState.new()
    state.set("remove_immutable_tracks",false)
    if doc.append_from_file(glb,state)!=OK: return false
    var actor=doc.generate_scene(state)
    if not actor: return false
    add_child(actor)
    var players=actor.find_children("*","AnimationPlayer",true,false)
    var meshes=actor.find_children("*","MeshInstance3D",true,false)
    if players.is_empty() or meshes.size()!=1: return false
    player=players[0]
    for key in CLIPS:
        if not player.has_animation(key): return false
    var surface=meshes[0].mesh.surface_get_material(0)
    if not surface is BaseMaterial3D or not surface.albedo_texture: return false
    mat.set_shader_parameter("surface_rgb",surface.albedo_texture)
    meshes[0].layers=14
    meshes[0].material_override=mat
    return true

func show_frame(mode: String,folder: String,id: int,seq: int,frame: int,yaw: float,height: float) -> bool:
    var key=[mode,folder,id]
    if binding!=key:
        for child in get_children():
            remove_child(child)
            child.queue_free()
        binding=key
        bytes=PackedByteArray()
        palette=[]
        offsets={}
        player=null
        cubes=null
        last_sample=-1
        current_sequence=-1
        loaded=setup(mode,folder,id)
    visible=loaded and seq>=0 and seq<8 and frame>=0 and frame<(5 if seq==7 else 6)
    if not visible: return false
    rotation.y=yaw
    scale=Vector3.ONE*height*.5
    position.y=.12+height*.5
    if current_sequence==seq and current_frame==frame: return true
    var clip=CLIPS[seq]
    var phase=float(frame)/(6 if seq<3 else (4 if seq==7 else 5))
    if player:
        if current_sequence!=seq:
            player.play(clip)
            player.pause()
        player.seek(phase*player.current_animation_length,true)
    else:
        var frames=offsets[clip]
        if not sample_voxels(frames[roundi(phase*(frames.size() if seq<3 else frames.size()-1))]):
            loaded=false
            hide()
            return false
    current_sequence=seq
    current_frame=frame
    return true
