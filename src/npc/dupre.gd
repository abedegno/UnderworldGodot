extends Node3D

# UW2 sequence order, independent of GLB clip order.
const CLIPS = ["idle","walking","idle_combat","attack_bash","attack_slash","attack_stab","attack_secondary","death"]
var binding = []
var loaded = false
var player: AnimationPlayer
var cubes: MultiMeshInstance3D
var bytes: PackedByteArray
var palette = []
var talorid = false
var pulse_materials: Array[ShaderMaterial] = []
var dialogue_pulse := 0

func _process(_delta):
    if talorid and visible:
        var camera = get_viewport().get_camera_3d()
        if camera:
            global_basis = camera.global_basis.orthonormalized().scaled(Vector3.ONE * scale.x)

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
    if not colors is Array or colors.is_empty() or not colors[0] is Array or colors[0].size() not in [32,35]: return false
    for rgb in colors[0]:
        if not rgb is Array or rgb.size()!=3: return false
        # Use alpha as a nimbus marker for the indexed shader, never blend picking IDs.
        var alpha = 128 if talorid and palette.size() < 16 else 255
        palette.append(Color8(int(rgb[0]),int(rgb[1]),int(rgb[2]),alpha))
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
            if count<1 or count>50000: return false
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
        if slot==0 or slot>=palette.size(): return false
        mm.set_instance_transform(i,Transform3D(Basis.IDENTITY,(origin+pos)*cell))
        mm.set_instance_color(i,palette[slot])
        start+=4
    cubes.multimesh=mm
    last_sample=cursor
    return true

func setup(mode: String,folder: String,id: int) -> bool:
    # Both Blog appearances share a pack. Keep the original binding for the rim.
    talorid = folder.get_base_dir().get_file() == "CR15"
    set_process(talorid)
    var void_blog=folder.ends_with("/CR20/85")
    if void_blog:
        folder=folder.get_base_dir().path_join("101")
    var path=folder.path_join("colours.lut")
    if not FileAccess.file_exists(path): return false
    var lut=FileAccess.get_file_as_bytes(path)
    if lut.size()!=32768: return false
    var mat=ShaderMaterial.new()
    var mokpo=folder.ends_with("/CR32/80")
    var mystell=folder.ends_with("/CR33/82")
    var dream=folder.get_file()=="84" or mokpo or mystell
    mat.shader=load("res://resources/shaders/iolo.gdshader" if dream else "res://resources/shaders/void_cr37.gdshader")
    if folder.ends_with("/CR26/32"):
        mat.set_shader_parameter("praecor_loth",true)
    elif folder.get_base_dir().get_file() == "CR16" and folder.get_file() in ["24", "25", "26", "28", "34", "73"]:
        mat.set_shader_parameter("cr16_ghost",true)
        mat.set_shader_parameter("dire_ghost",folder.get_file() in ["25", "28", "73"])
        mat.set_shader_parameter("white_gown",folder.get_file() == "73")
        mat.set_shader_parameter("red_source",folder.get_file() == "28")
    if dream:
        mat.set_shader_parameter("mokpo",mokpo)
        mat.set_shader_parameter("mystell",mystell)
    if dream or void_blog or folder.ends_with("/CR20/86"):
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
    if talorid: mat.set_shader_parameter("talorid",true)
    mat.set_shader_parameter("textured",mode=="model")
    if mode=="voxel":
        if not load_voxels(folder): return false
        cubes.layers=14
        cubes.material_override=mat
        if talorid: pulse_materials.append(mat)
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
    if players.is_empty() or meshes.is_empty(): return false
    player=players[0]
    for key in CLIPS:
        if not player.has_animation(key): return false
    # CR27 keeps the staff and spell particles on separate, solid-colour meshes.
    for part in meshes:
        part.layers=14
        for i in part.mesh.get_surface_count():
            var surface=part.mesh.surface_get_material(i)
            if not surface is BaseMaterial3D: return false
            var texture=surface.albedo_texture
            if not texture:
                var pixel=Image.create(1,1,false,Image.FORMAT_RGB8)
                pixel.fill(surface.albedo_color)
                texture=ImageTexture.create_from_image(pixel)
            var material=mat.duplicate()
            material.set_shader_parameter("surface_rgb",texture)
            part.set_surface_override_material(i,material)
            if talorid: pulse_materials.append(material)
    return true

# Frame counts in the DOS animation tables, in CLIPS order.
const LENGTHS = {
    "CR00": [4,6,6,5,5,5,5,3],
    "CR02": [5,6,6,6,6,6,6,5],
    "CR01": [6,6,6,5,5,5,5,5],
    "CR36": [4,6,4,6,6,6,5,6],
    "CR22": [4,4,4,4,4,4,4,4],
    "CR20": [6,6,6,5,5,6,6,6],
    "CR05": [4,6,6,6,6,6,6,6],
    "CR06": [4,6,4,7,7,7,7,6],
    "CR07": [4,6,4,7,6,6,6,6],
    "CR04": [6,6,6,6,6,6,6,6],
    "CR15": [6,6,4,4,4,4,4,6],
    "CR12": [4,6,5,5,5,5,5,5],
    "CR25": [6,6,4,4,4,4,4,6],
    "CR16": [4,4,4,4,4,4,4,4],
    "CR26": [5,5,5,5,5,5,5,5],
    "CR32": [6,6,6,6,6,6,6,6],
    "CR33": [6,6,6,6,6,6,6,6],
    "CR27": [6,6,6,6,6,6,6,6]
}

func show_frame(mode: String,folder: String,id: int,seq: int,frame: int,yaw: float,height: float,pulse: int = 0) -> bool:
    var key=[mode,folder,id]
    if binding!=key:
        for child in get_children():
            remove_child(child)
            child.queue_free()
        binding=key
        pulse_materials.clear()
        dialogue_pulse = 0
        bytes=PackedByteArray()
        palette=[]
        offsets={}
        player=null
        cubes=null
        last_sample=-1
        current_sequence=-1
        loaded=setup(mode,folder,id)
    var lengths=LENGTHS.get(folder.get_base_dir().get_file(),[6,6,6,6,6,6,6,5])
    visible=loaded and seq>=0 and seq<8 and frame>=0 and frame<lengths[seq]
    if not visible: return false
    # A rear attack can reuse the exact idle frame. Change its tag even on a pose cache hit.
    if talorid and dialogue_pulse != pulse:
        dialogue_pulse = pulse
        for material in pulse_materials:
            material.set_shader_parameter("dialogue_pulse", pulse)
    var body = folder.get_base_dir().get_file()
    # Both CR00 exports use the same diagonal bind pose as the studio viewer.
    if not talorid: rotation.y=yaw - (deg_to_rad(30.0) if body=="CR00" else 0.0)
    scale=Vector3.ONE*height*.5
    # The CR12 paws are at -0.59 in bind space. Keep them on the sprite floor.
    # Imp fall reaches -0.808. Preserve the hover above the final pose.
    var floor_offset = .81 if body=="CR04" else (.59 if body=="CR12" else 1.0)
    if body=="CR00": floor_offset=.338 if player else .352
    # CR02 has its origin at paw level.
    if body=="CR02": floor_offset=0.0
    if body=="CR01": floor_offset=.51
    if body=="CR36": floor_offset=.95
    position.y=.12+scale.y*floor_offset
    if current_sequence==seq and current_frame==frame: return true
    var clip=CLIPS[seq]
    var direct_frames = body in ["CR02","CR05","CR06","CR07","CR20","CR22"]
    # CR20 and CR22 non-looping clips include the last pose at the end of the track.
    var include_end = seq >= 3 and (body in ["CR20","CR22"] or not direct_frames)
    var phase=float(frame)/(lengths[seq]-1 if include_end else lengths[seq])
    if player:
        if current_sequence!=seq:
            # Godot 4.3 drops constant GLB tracks. Clear the previous pose
            # before the next clip, including the shoulders and helmet.
            if direct_frames or body in ["CR00","CR01","CR04","CR12","CR15","CR36"]:
                for skeleton in find_children("*","Skeleton3D",true,false):
                    skeleton.reset_bone_poses()
            player.play(clip)
            player.pause()
        player.seek(phase*player.current_animation_length,true)
    else:
        var frames=offsets[clip]
        if direct_frames and frames.size()!=lengths[seq]:
            hide()
            return false
        if not sample_voxels(frames[frame if direct_frames else roundi(phase*(frames.size() if seq<3 else frames.size()-1))]):
            loaded=false
            hide()
            return false
    current_sequence=seq
    current_frame=frame
    return true
