using System;
using System.Diagnostics;
using System.Linq;
using Godot;

namespace Underworld
{
    public partial class npc : objectInstance
    {
        //public static int TESTITEM_ID = 74;
        Label3D myLabel;

        /// <summary>
        /// global shader for npcs.
        /// </summary>
        public static Shader textureshader;

        /// <summary>
        /// Mesh this sprite is drawn on
        /// </summary>
        public uwMeshInstance3D sprite;

        /// <summary>The creature's 3D model when enhancements.crittermodels draws it (crittermodel.cs), else null.</summary>
        public CritterModel.Instance model;
        private Node3D fighterVisual;
        private void UpdateFighter(CritterArt art, int sequence, int facing)
        {
            if (sprite == null) return;
            var settings = uwsettings.instance;
            var mode = settings?.enhancements.crittermodels;
            // DOS body numbers are octal. Match only known placements on shared bodies.
            string namedBody = (art.FileID, uwobject.item_id, art.Uw2Palette, uwobject.npc_whoami, playerdat.dungeon_level) switch
            {
                (30, 107, 0, 29, 52) when uwobject.index == 252 => "CR36", // Lethe
                (5, 106, 1, 30, 52) when uwobject.index == 255 => "CR05", // Morphius
                (16, 92, 0, 4, 14) when uwobject.index == 255 => "CR20", // Garg
                (16, 92, 0, 101, 59) when uwobject.index == 255 => "CR20", // Blog
                (16, 92, 0, 85, 65) when uwobject.index == 248 => "CR20", // Ethereal Blog
                (16, 92, 0, 86, 69) when uwobject.index == 242 => "CR20", // Rawstag
                (18, 97, 1, 74, 25) when uwobject.index == 230 => "CR22", // Sentinel 868
                (6, 73, 0, _, _) => "CR06",
                (7, 74, 0, _, _) => "CR07",
                (0, 64, 0, 0, _) or (0, 78, 1, 0, _) or (0, 80, 2, 0, _) => "CR00",
                (2, 67, 0, 0, _) or (2, 68, 1, 0, _) => "CR02",
                (1, 65, 0, 0, _) or (1, 66, 1, 0, _) => "CR01",
                (4, 75, 0, _, _) or (4, 71, 1, _, _) => "CR04",
                (13, 84, 0, _, _) => "CR15",
                (10, 81, 0, _, _) or (10, 87, 1, _, _) => "CR12",
                (27, 113, 0, 44, 17) when uwobject.index == 251 => "CR33", // Mystell
                (27, 113, 0, 82, 68) when uwobject.index == 250 => "CR33", // Ethereal Mystell
                (27, 113, 0, 42, 17) when uwobject.index == 254 => "CR33", // Kintara
                (27, 126, 1, 137, 1) when uwobject.index == 245 => "CR33", // Nanna
                (27, 113, 0, 138, 1) when uwobject.index == 216 => "CR33", // Nell
                (26, 114, 1, 72, 26) when uwobject.index == 252 => "CR32", // Mokpo
                (26, 91, 2, 80, 69) when uwobject.index == 254 => "CR32", // Ethereal Mokpo
                // Shared IDs occur on other bodies and temporary opponents. Match placed records only.
                (26, 112, 0, 102, 57) when uwobject.index == 245 => "CR32",
                (26, 112, 0, 106, 57) when uwobject.index == 230 => "CR32",
                (26, 112, 0, 0, 69) when uwobject.index == 224 => "CR32",
                (26, 112, 0, 100, 57) => "CR32", // Krilner
                (26, 112, 0, 43 or 52 or 56 or 57, 17) => "CR32", // Ogri, Chirl, Aron and Bishay
                (26, 112, 0, 7 or 8, 12) => "CR32", // Marcus and Felix
                (26, 112, 0, 6, 16) => "CR32", // Bishop
                (26, 112, 0, 128, 3) => "CR32", // Fissif
                (26, 112, 0, 131 or 140 or 143, 1) => "CR32", // Charles, Patterson and Feridwyn
                (25, 120, 0, 135, 1) => "CR31", // Julia
                (25, 120, 0, 149, 1) => "CR31", // Castle guard
                (25, 120, 0, 0 or 102 or 106, 57) => "CR31", // Level 57 warriors
                (25, 123, 1, 168, 1) => "CR31", // Syria
                (25, 123, 1, 47, 1 or 17) => "CR31", // Mors Gotha
                (21, 122, 0, 142, 1) => "CR25", // LordBritish
                (21, 122, 0, 50, 17) => "CR25", // LordThibris
                (21, 105, 1, 31, 52) => "CR25", // LordUmbria
                (22, 117, 1, 97, 57) when uwobject.index == 229 => "CR26", // Zogith
                (22, 117, 1, 105, 17) when uwobject.index == 226 => "CR26", // Merzan
                (14, 85, 0, 24, 50) when uwobject.index == 253 => "CR16", // Molloy
                (14, 98, 1, 25, 50) when uwobject.index == 251 => "CR16", // Helena
                (14, 98, 1, 28, 50) when uwobject.index == 254 => "CR16", // Reef
                (14, 98, 1, 73, 26) when uwobject.index == 251 => "CR16", // Beatrice
                (14, 85, 0, 26, 50) when uwobject.index == 255 => "CR16", // Trystero
                (14, 85, 0, 34, 51) when uwobject.index == 238 => "CR16", // Silanus
                (22, 93, 2, 32, 52) when uwobject.index == 250 => "CR26", // PraecorLoth
                (22, 117, 1, 88, 41) when uwobject.index == 252 => "CR26", // Elster
                (22, 117, 1, 81, 65) when uwobject.index == 242 => "CR26", // Prinx
                (22, 117, 1, 130, 1) => "CR26", // Nystul
                (22, 115, 0, 139, 1) => "CR26", // Nelson
                (22, 117, 1, 96, 58) => "CR26", // Zoranthus
                (23, 119, 2, 45, 17) => "CR27", // Altara
                (23, 119, 2, 141, 1) => "CR27", // LadyTory
                (23, 116, 1, 136, 1) => "CR27", // Miranda
                (23, 118, 0, 98, 57) => "CR27", // Zaria
                _ => null
            };
            bool supported = (uwobject.item_id, art.Uw2Palette, uwobject.npc_whoami) switch
            {
                (121, 0, 133) => playerdat.dungeon_level == 1, // Geoffrey
                (121, 0, 103) => playerdat.dungeon_level == 57, // Jospur
                (108, 2, 49) => playerdat.dungeon_level == 17, // Relk
                (121, 0, 41) => playerdat.dungeon_level == 17, // Lobar
                (110, 1, 132) => true, // Dupre
                (110, 1, 99) => playerdat.dungeon_level == 57, // Dorstag
                (110, 1, 134) => playerdat.dungeon_level == 1, // Iolo
                (110, 1, 84) => playerdat.dungeon_level == 69, // Ethereal Iolo
                _ => false
            };
            // Shared identities also occur on other bodies. Limit these to known CR30 placements.
            string shared = (uwobject.item_id, art.Uw2Palette, uwobject.npc_whoami, playerdat.dungeon_level) switch
            {
                (108, 2, 40 or 60, 17) or (108, 2, 75, 18) => "orange",
                (121, 0, 129, 1) or (121, 0, 0 or 102 or 106, 57) => "green",
                _ => null
            };
            if (_RES != GAME_UW2 || !(namedBody != null || (art.FileID == 24 && (supported || shared != null))) ||
                uwobject.npc_goal == (byte)npc_goals.npc_goal_petrified ||
                (mode != "model" && mode != "voxel") || string.IsNullOrEmpty(settings?.modelpath))
            {
                if (fighterVisual != null)
                {
                    fighterVisual.Hide();
                    fighterVisual.QueueFree();
                    fighterVisual = null;
                    sprite.Visible = true;
                }
                return;
            }
            if (fighterVisual == null)
            {
                var script = GD.Load<GDScript>("res://src/npc/dupre.gd");
                if (script == null) return;
                fighterVisual = script.New().As<Node3D>();
                sprite.GetParent().AddChild(fighterVisual);
            }
            if (namedBody is "CR06" or "CR07" or "CR15") shared = "0";
            if (namedBody == "CR00") shared = art.Uw2Palette.ToString();
            if (namedBody is "CR01" or "CR02" or "CR04" or "CR12") shared = art.Uw2Palette == 0 ? "0" : "1";
            // Named variants apply only at their own placements. Older packs retain the shared model.
            if ((namedBody != "CR04" || art.Uw2Palette == 0) && (namedBody, uwobject.npc_whoami, playerdat.dungeon_level, uwobject.index) is
                ("CR04", 145, 4, 201) or
                ("CR06", 16, 16, 250) or ("CR06", 146, 4, 222) or ("CR06", 147, 4, 227) or
                ("CR07", 3, 14, 253) or ("CR07", 11, 11, 251) or ("CR07", 17, 12, 251) or
                ("CR12", 53, 17, 248) or ("CR12", 54, 17, 250) or ("CR12", 55, 17, 247) or
                ("CR15", 153, 34, 255) or ("CR15", 156, 33, 251))
            {
                var identity = uwobject.npc_whoami.ToString();
                var folder = System.IO.Path.Combine(settings.modelpath, "uw2", namedBody, identity);
                if (System.IO.File.Exists(System.IO.Path.Combine(folder, "colours.lut")) &&
                    (mode == "model" ? System.IO.File.Exists(System.IO.Path.Combine(folder, "0-smooth.glb")) :
                        System.IO.File.Exists(System.IO.Path.Combine(folder, "motion.vox")) &&
                        System.IO.File.Exists(System.IO.Path.Combine(folder, "model-palettes.json"))))
                    shared = identity;
            }
            if (namedBody == "CR31" && playerdat.dungeon_level == 57) shared = "warrior";
            if (namedBody == "CR32" && uwobject.npc_whoami is 0 or 102 or 106) shared = "ochre";
            string path = System.IO.Path.Combine(settings.modelpath, "uw2", namedBody ?? "CR30", shared ?? uwobject.npc_whoami.ToString());
            // Determine true idle before rear combat frames are mapped to idle poses.
            int dialoguePulse = namedBody == "CR15" && sequence == 0 &&
                playerdat.dungeon_level == 33 && uwobject.npc_whoami == 159
                ? uwobject.index switch { 254 => 1, 255 => -1, _ => 0 } : 0;
            int displayFrame = uwobject.AnimationFrame;
            // CR00 shows the first five crawl frames outside its frontal attack views.
            if (namedBody == "CR00" && sequence is >= 3 and <= 6 && facing is not (3 or 4 or 5))
                sequence = 1;
            // CR02 only strikes in the three front views. The rear diagonals
            // repeat the last idle frame. Side and rear views hold guard.
            if (namedBody == "CR02" && sequence is >= 2 and <= 6)
            {
                if (facing is 1 or 7)
                {
                    sequence = 0;
                    displayFrame = System.Math.Min(displayFrame, 4);
                }
                else if (facing is 0 or 2 or 6)
                {
                    // The final left guard frame uses DOS idle frame 58.
                    if (facing == 6 && sequence == 2 && displayFrame == 5)
                    {
                        sequence = 0;
                        displayFrame = 0;
                    }
                    else sequence = 2;
                }
            }
            // CR01 reuses the first flight frames outside the three frontal DOS views.
            if (namedBody == "CR01" && sequence is >= 2 and <= 6 && facing is not (3 or 4 or 5))
                sequence = 0;
            // CR15 uses idle frames 3,4,5,4 outside the frontal combat sector.
            if (namedBody == "CR15" && sequence is >= 2 and <= 6 && facing < 5 && displayFrame < 4)
            {
                sequence = 0;
                displayFrame = displayFrame == 3 ? 4 : displayFrame + 3;
            }
            sprite.Visible = !fighterVisual.Call("show_frame", mode, path, (int)uwobject.index,
                sequence, displayFrame, CritterModel.Turn(uwobject),
                ArtLoader.NPCSpriteScale * (namedBody switch { "CR00" => 52f, "CR02" => 100f, "CR01" => 108f, "CR04" => 62f, "CR22" => 82f, "CR20" => 97f, "CR06" or "CR07" => 70f, "CR33" => 64f, "CR31" => 65f, "CR26" or "CR27" => 72f, _ => 69f }), dialoguePulse).AsBool();
        }

        private Node3D voidVisual;
        private bool dreamActive;

        // Only the four paired dream identities. Check body and level as well as whoami.
        private void UpdateDream(CritterArt art, int frame)
        {
            var mode = uwsettings.instance?.enhancements.crittermodels;
            bool enabled = _RES == GAME_UW2 && (mode == "model" || mode == "voxel")
                && uwobject.npc_goal != (byte)npc_goals.npc_goal_petrified
                && (uwobject.npc_whoami, uwobject.item_id, playerdat.dungeon_level) is
                    (84, 110, 69) or (82, 113, 68) or (80, 91, 69) or (85, 92, 65);
            if (enabled != dreamActive)
            {
                material.SetShaderParameter("dream", enabled);
                dreamActive = enabled;
            }
            if (!enabled) return;
            var eyes = DreamEyes(art.FileID, frame);
            material.SetShaderParameter("dream_eyes", eyes);
        }

        // Padded sprite coordinates. Leave turns, rear frames and falls without eye lights.
        private static Vector3 DreamEyes(int body, int frame) => (body, frame) switch
        {
            (16, 0) => new Vector3(32, 12, 4),
            (16, 1) => new Vector3(35, 14, 4),
            (16, 2) => new Vector3(38, 15, 4),
            (16, 3) => new Vector3(37, 13, 4),
            (16, 4) => new Vector3(35, 14, 4),
            (16, 5) => new Vector3(33, 16, 4),
            (16, 48) => new Vector3(43, 12, 4),
            (16, 49) => new Vector3(45, 13, 4),
            (16, 50) => new Vector3(42, 14, 4),
            (16, 52) => new Vector3(40, 16, 4),
            (16, 54) => new Vector3(39, 14, 4),
            (16, 55) => new Vector3(38, 17, 4),
            (16, 56) => new Vector3(44, 17, 4),
            (16, 57) => new Vector3(46, 15, 4),
            (16, 58) => new Vector3(47, 19, 4),
            (16, 59) => new Vector3(41, 17, 4),
            (24, 0) => new Vector3(22, 6, 2),
            (24, 1) => new Vector3(20, 7, 2),
            (24, 2) => new Vector3(18, 7, 2),
            (24, 3) => new Vector3(19, 6, 2),
            (24, 4) => new Vector3(21, 8, 2),
            (24, 5) => new Vector3(22, 6, 2),
            (24, 48) => new Vector3(21, 7, 2),
            (24, 49) => new Vector3(21, 7, 2),
            (24, 50) => new Vector3(22, 8, 2),
            (24, 51) => new Vector3(22, 8, 2),
            (24, 52) => new Vector3(21, 7, 2),
            (24, 53) => new Vector3(21, 7, 2),
            (24, 66) => new Vector3(22, 7, 2),
            (24, 71) => new Vector3(22, 7, 2),
            (26, 0) => new Vector3(23, 6, 2),
            (26, 1) => new Vector3(21, 7, 2),
            (26, 2) => new Vector3(19, 7, 2),
            (26, 3) => new Vector3(20, 6, 2),
            (26, 4) => new Vector3(21, 8, 2),
            (26, 5) => new Vector3(24, 6, 2),
            (26, 60) => new Vector3(31, 5, 2),
            (26, 61) => new Vector3(31, 5, 2),
            (27, 0) => new Vector3(23, 7, 2),
            (27, 1) => new Vector3(21, 8, 2),
            (27, 2) => new Vector3(19, 8, 2),
            (27, 3) => new Vector3(20, 7, 2),
            (27, 4) => new Vector3(21, 9, 2),
            (27, 5) => new Vector3(24, 8, 2),
            (27, 48) => new Vector3(29, 7, 2),
            (27, 49) => new Vector3(29, 7, 2),
            (27, 50) => new Vector3(30, 7, 2),
            (27, 51) => new Vector3(29, 7, 2),
            (27, 52) => new Vector3(30, 7, 2),
            (27, 53) => new Vector3(29, 7, 2),
            (27, 60) => new Vector3(31, 7, 2),
            (27, 61) => new Vector3(31, 7, 2),
            _ => Vector3.Zero
        };

        private void UpdateVoidVisual(CritterArt art, int sequence)
        {
            if (sprite == null) { return; }
            var settings = uwsettings.instance;
            var mode = settings?.enhancements.crittermodels;
            if (art.FileID != 31 || (mode != "model" && mode != "voxel") ||
                string.IsNullOrEmpty(settings?.modelpath) || uwobject.npc_goal != 11)
            {
                if (voidVisual != null)
                {
                    voidVisual.Hide();
                    voidVisual.QueueFree();
                    voidVisual = null;
                    sprite.Visible = true;
                }
                return;
            }
            if (voidVisual == null)
            {
                var script = GD.Load<GDScript>("res://src/npc/void_fx.gd");
                if (script == null) { return; }
                voidVisual = script.New().As<Node3D>();
                sprite.GetParent().AddChild(voidVisual);
            }
            var path = System.IO.Path.Combine(settings.modelpath, "uw2", "CR37");
            sprite.Visible = !voidVisual.Call("bind_game", art.FileID, (int)uwobject.item_id,
                art.Uw2Palette, (int)uwobject.npc_goal, sequence, mode, path, (int)uwobject.index).AsBool();
        }
        // public uwMeshInstance3D sprite_xfer;
        // public uwMeshInstance3D sprite_objectinfo;

        /// <summary>
        /// The material for rendering this unique npc
        /// </summary>
        public ShaderMaterial material;
        // public ShaderMaterial material_xfer;
        // public ShaderMaterial material_objectinfo;

        /// <summary>
        /// Used to pick the sprite at a particular angle.
        /// </summary>
        static byte[] NPCAnimationHeadingTable = { 0x0, 0x0, 0x0, 0x1, 0x1, 0x1, 0x2, 0x2, 0x2, 0x2, 0x2, 0x3, 0x3, 0x3, 0x4, 0x4, 0x4, 0x4, 0x4, 0x5, 0x5, 0x5, 0x6, 0x6, 0x6, 0x6, 0x6, 0x7, 0x7, 0x7, 0x0, 0x0 };

        /// <summary>
        /// Possible AI goals
        /// </summary>
        public enum npc_goals : byte
        {
            npc_goal_stand_still_0 = 0,
            npc_goal_goto_1 = 1,
            npc_goal_wander_2_confusion = 2,  //used in confusion spell
            npc_goal_follow = 3,
            npc_goal_wander_4 = 4, //possibly this should be another standstill goal
            npc_goal_attack_5 = 5,
            npc_goal_fear_6 = 6,  //goal appears to be attack at a distance using ranged weapons, but also fear??
            npc_goal_stand_still_7 = 7, //same hehaviour as 0
            npc_goal_charmed_8 = 8, //8 is the goal the npc gets when charmed, castle npcs have this too.
            npc_goal_attack_9 = 9, //goal appears to also be attack at a distance, possibly using magic attacks
            npc_goal_want_to_talk = 10,
            npc_goal_stand_still_11 = 11, //This goal is only seen in ethereal void creatures. 0xB
            npc_goal_stand_still_12 = 12,
            npc_goal_unk13 = 13,
            npc_goal_unk14 = 14,
            npc_goal_petrified = 15
        };


        public npc(uwObject _uwobject)
        {
            uwobject = _uwobject;
            try
            {
                SetAnimSprite(animationNo: uwobject.npc_animation, frameNo: uwobject.AnimationFrame, relativeHeading: CalculateFacingAngleToNPC(uwobject));
            }
            catch (Exception ex)
            {
                Debug.Print($"{ex.ToString()}");
            }
        }

        /// <summary>
        /// Creates a rendered version of this object in the gameworld
        /// </summary>
        /// <param name="parent"></param>
        /// <param name="obj"></param>
        /// <returns></returns>
        public static npc CreateInstance(Node3D parent, uwObject obj, string name)
        {
            //obj.item_id = TESTITEM_ID;
            //obj.npc_hp = 1;
            var n = new npc(obj);

            var a_sprite = new uwMeshInstance3D(); //new Sprite3D();
            a_sprite.Name = name;
            a_sprite.Mesh = new QuadMesh();
            a_sprite.Mesh.SurfaceSetMaterial(0, n.material);
            a_sprite.Mesh.Set("size", n.FrameSize);
            n.sprite = a_sprite;
            parent.AddChild(a_sprite);
            a_sprite.Position = new Vector3(0, n.FrameSize.Y / 2 + 0.12f, 0);
            //a_sprite.CreateConvexCollision();
            if (_RES != GAME_UW2)
            {
                var art = CritterArt.GetCritter(obj.item_id & 0x3F);
                n.model = CritterModel.Get(art)?.Create(parent, obj, art);
            }
            n.SetAnimSprite(animationNo: obj.npc_animation, frameNo: obj.AnimationFrame, relativeHeading: CalculateFacingAngleToNPC(obj));

            if (ObjectCreator.printlabels)
            {
                string animname;
                animname = CritterArt.GetAnimName(obj.npc_animation, CalculateFacingAngleToNPC(obj));
                Label3D obj_lbl = new();
                obj_lbl.Text = $"{name} {obj.item_id & 0x3F} \nAnim={obj.npc_animation} Frame={obj.AnimationFrame} {animname}\n Goal {obj.npc_goal} Gtarg{obj.npc_gtarg}\nHP:{obj.npc_hp}/{critterObjectDat.avghit(obj.item_id)}";
                obj_lbl.Font = uimanager.instance.Font4X5P;
                obj_lbl.FontSize = 16;
                obj_lbl.Billboard = BaseMaterial3D.BillboardModeEnum.Enabled;
                obj_lbl.Position = new Vector3(0f, 0.6f, 0f);
                parent.AddChild(obj_lbl);
                n.myLabel = obj_lbl;
            }
            obj.instance = n;
            return n;
        }

        static npc()
        {
            textureshader = (Shader)ResourceLoader.Load("res://resources/shaders/uwnpc_allred.gdshader");
        }

        public void SetAnimSprite(int animationNo, short frameNo, int relativeHeading)
        {
            if (_RES != GAME_UW2)
            {
                SetAnimSpriteUW1(animationNo, frameNo, relativeHeading);
                return;
            }
            if (uwobject.AnimationFrame >= 8)
            {
                uwobject.AnimationFrame = 0;
            }
            string animname = CritterArt.GetAnimName(animationNo, relativeHeading); // "idle_front";
            var crit = CritterArt.GetCritter(
                CritterToLoad: this.uwobject.item_id & 0x3F, 
                GetStoneArt: (_RES == GAME_UW2) && (this.uwobject.npc_goal== (byte)npc.npc_goals.npc_goal_petrified));
            if (crit.Animations.ContainsKey(animname))
            {
                uwobject.AnimationFrame = (byte)ApplyCritterAnimation(obj: uwobject, animationNo: animationNo, frameNo: frameNo, animname: animname, crit: crit);
            }
            else
            {
                if ((animationNo == ANIMATION_COMBAT_SLASH) || (animationNo == ANIMATION_COMBAT_STAB))
                {
                    animationNo = ANIMATION_COMBAT_BASH;//fallback to bash when unable to load slash or stab.
                }
                else
                {
                    uwobject.npc_animation = 0; //default animation to zero;
                    Debug.Print($"{animname} ({animationNo}) was not found for {this.uwobject.a_name}");
                }

                uwobject.AnimationFrame = (byte)ApplyCritterAnimation(obj: uwobject, animationNo: animationNo, frameNo: frameNo, animname: CritterArt.GetAnimName(0, 0), crit: crit);
            }
            UpdateFighter(crit, animationNo, relativeHeading);
            UpdateVoidVisual(crit, animationNo);
            if (ObjectCreator.printlabels)
            {
                if (myLabel != null)
                {
                    myLabel.Text = $"{uwobject.a_name} {uwobject.item_id & 0x3F} \nAnim={uwobject.npc_animation} Frame={uwobject.AnimationFrame} {animname}\n Goal {uwobject.npc_goal} Gtarg{uwobject.npc_gtarg}\nHP:{uwobject.npc_hp}/{critterObjectDat.avghit(uwobject.item_id)}";
                }
            }
        }

        /// <summary>
        /// Draws a UW1 critter the way do_obj and do_uwcrit do, without changing its sequence or
        /// frame: the AI counts its frames whatever the art holds. A sequence below 0x20 other than
        /// dying is drawn only when the critter faces the viewer, else its standing view
        /// (uw1 DRAWOBJ.C:214-217). A frame the animation lacks draws the first image of its page,
        /// and a sequence with no animation draws nothing (uw1 PGCACHE.ASM:917-934).
        /// </summary>
        private void SetAnimSpriteUW1(int animationNo, short frameNo, int relativeHeading)
        {
            int sequence = animationNo;
            if ((animationNo < 0x20) && (animationNo != ANIMATION_DEATH) && (((relativeHeading + 5) & 7) >= 3))
            {
                animationNo = ANIMATION_IDLE;
            }
            string animname = CritterArt.GetAnimName(animationNo, relativeHeading);
            var crit = CritterArt.GetCritter(this.uwobject.item_id & 0x3F);
            SetCritterMaterial(uwobject);
            if (crit.Animations.TryGetValue(animname, out var anim))
            {
                ShowCritterSprite(crit, (frameNo < 8) && (anim.animIndices[frameNo] != -1) ? anim.animIndices[frameNo] : anim.pageFirstSprite);
                if (sprite != null)
                {
                    sprite.Visible = true;
                }
            }
            else if (sprite != null)
            {
                sprite.Visible = false;
            }
            if (model != null)
            {
                // drawn as a model instead (enhancements.crittermodels): the sprite is still chosen as
                // before, and hidden
                model.Show(uwobject, sequence, frameNo);
                if (sprite != null)
                {
                    sprite.Visible = false;
                }
            }
            if (ObjectCreator.printlabels)
            {
                if (myLabel != null)
                {
                    myLabel.Text = $"{uwobject.a_name} {uwobject.item_id & 0x3F} \nAnim={uwobject.npc_animation} Frame={uwobject.AnimationFrame} {animname}\n Goal {uwobject.npc_goal} Gtarg{uwobject.npc_gtarg}\nHP:{uwobject.npc_hp}/{critterObjectDat.avghit(uwobject.item_id)}";
                }
            }
        }

        private void SetCritterMaterial(uwObject obj)
        {
            if (material == null)
            {//create the initial material
                var newmaterial = new ShaderMaterial();
                newmaterial.Shader = textureshader;

                newmaterial.SetShaderParameter("albedo", new Color(1, 1, 1, 1));
                newmaterial.SetShaderParameter("uv1_scale", new Vector3(1, 1, 1));
                newmaterial.SetShaderParameter("uv2_scale", new Vector3(1, 1, 1));
                newmaterial.SetShaderParameter("UseAlpha", true);
                newmaterial.SetShaderParameter("objectindex_lowerbytes", obj.index & 0xFF);
                newmaterial.SetShaderParameter("objectindex_upperbytes", (obj.index>>8) & 0xFF);                
                material = newmaterial;
            }
        }

        /// <summary>
        /// Shows the critter's sprite spriteNo.
        /// </summary>
        private void ShowCritterSprite(CritterArt crit, int spriteNo)
        {
            //Render nonxfer bits
            var texture = crit.animSprites[spriteNo];
            UpdateDream(crit, spriteNo);
            FrameSize = new Vector2(
                ArtLoader.NPCSpriteScale * texture.GetWidth(),
                ArtLoader.NPCSpriteScale * texture.GetHeight()
                );
            material.SetShaderParameter("texture_albedo", (Texture)texture);
            if (sprite != null)
            {
                sprite.Mesh.Set("size", FrameSize);
                sprite.Layers = main.LayerGeo | main.LayerObjectInfo | main.LayerXFER;
            }
        }

        private short ApplyCritterAnimation(uwObject obj, int animationNo, short frameNo, string animname, CritterArt crit)
        {
            var anim = crit.Animations[animname];
            SetCritterMaterial(obj);

            //assign the params to the shader
            if (frameNo >= 8) { frameNo = 0; }
            if (anim.animIndices[frameNo] == -1)
            {
                frameNo = 0;
            }

            if (anim.animIndices[frameNo] != -1)
            {
                ShowCritterSprite(crit, anim.animIndices[frameNo]);
                return frameNo;
            }
            else
            {
                Debug.Print($"invalid animation {animationNo} {frameNo} for {this.uwobject.item_id}");
            }
            return 0;
        }


        public static void RedrawAnimation(uwObject n)
        {
            short CalcedFacing = CalculateFacingAngleToNPC(n);
            var np = (npc)(n.instance);
            if (np != null)
            {
                np.SetAnimSprite(n.npc_animation, n.AnimationFrame, CalcedFacing);
            }
        }

        /// <summary>
        /// Works out which animation angle to use based on player camera and npc heading.
        /// </summary>
        /// <param name="n"></param>
        /// <returns></returns>
        public static short CalculateFacingAngleToNPC(uwObject n)
        {
            var ax = (playerdat.CameraPointer2C + motion.PlayerCardinalHeadingLookupTable[playerdat.CameraYawHeadingRelated_2B52]) >> 0xB;
            ax = ((0x20 + (n.heading << 2)) - ax) & 0x1F; //index to lookup an animation table.
            var result = NPCAnimationHeadingTable[ax];
            //Debug.Print($"npc {n.a_name} {n.heading} -> {result}");
            return result;
        }

        public static bool LookAt(uwObject critter)
        {
            if ((critter.npc_whoami >= 240) && (critter.npc_whoami != 248))//Ethereal void creatures 
            {
                EtheralVoidNPCDescription(critter);
            }
            else
            {
                if ((_RES != GAME_UW2) && (critter.npc_whoami == 248))
                {//slasher of veils
                    var name = critter.a_name;
                    uimanager.AddToMessageScroll($"You see {name}");
                }
                else
                {
                    RegularNPCDescription(critter);
                }
            }
            return true;
        }

        /// <summary>
        /// Describes Mr Jaws and his friends
        /// </summary>
        /// <param name="critter"></param>
        private static void EtheralVoidNPCDescription(uwObject critter)
        {
            if (_RES == GAME_UW2)
            {
                var id = critter.npc_animation + 277;
                var name = GameStrings.GetString(1, id);
                uimanager.AddToMessageScroll($"You see {name}");
            }
            else
            {
                uimanager.AddToMessageScroll($"You see {critter.a_name.Replace("_", " ")}");
            }
        }

        /// <summary>
        /// Describes an NPC in terms of their mood, race and name
        /// </summary>
        /// <param name="critter"></param>
        private static void RegularNPCDescription(uwObject critter)
        {
            var name = critter.a_name;
            var lowercasename = char.IsLower(name.First<char>());//check if name is lower case. if so do not print it
            string npcrace = GameStrings.GetObjectNounUW(critter.item_id);
            var mood = GameStrings.GetString(5, 96 + critter.npc_attitude);

            var article = "a";
            switch (mood.ToUpper().Substring(0, 1))
            {
                case "A":
                case "E":
                case "I":
                case "O":
                case "U":
                    article = "an"; break;

            }
            if ((critter.npc_whoami != 0))
            {
                if (lowercasename)
                {//print the whoami as the race only
                    uimanager.AddToMessageScroll($"You see {article} {mood} {name}");
                }
                else
                {//print race
                    uimanager.AddToMessageScroll($"You see {article} {mood} {npcrace} named {name}");
                }
            }
            else
            {
                uimanager.AddToMessageScroll($"You see {article} {mood} {npcrace}");
            }
        }

        /// <summary>
        /// Gets a list of spells and properties the npc has.
        /// </summary>
        /// <param name="critter"></param>
        /// <param name="prop"></param>
        /// <returns></returns>
        public static bool ListNPCProperties(uwObject critter, out string propertystring)
        {
            var propertycount = 0;
            byte[] prop = new byte[] { 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff };
            propertystring = "";
            if (critterObjectDat.NPCPower_0x2DBits1To7(critter.item_id) != 0)
            {
                int si = 0;

                for (si = 0; si < 3; si++)
                {//read in the spells
                    prop[si] = (byte)critterObjectDat.spell(critter.item_id, si);
                }
                if (critterObjectDat.generaltype(critter.item_id) == 0x17)
                {//liches?
                    if (critterObjectDat.isFlier(critter.item_id))
                    {
                        prop[si++] = 0x39;//can cast fly
                    }
                    if (critterObjectDat.dooropenskill(critter.item_id) >= 0x2D)
                    {
                        prop[si++] = 0x23;//can cast open
                    }
                    var testdam = 1;
                    var scale = damage.ScaleDamage(critter.item_id, ref testdam, 8);

                    if (scale == 0)
                    {
                        prop[si++] = 0x1C; //can cast flameproof
                    }

                    if (critterObjectDat.NPCPower_0x2DBits1To7(critter.item_id) >= 0x19)
                    {
                        if (critterObjectDat.level(critter.item_id) >= 9)
                        {
                            prop[si++] = 0x3b; //can cast ironflesh
                            propertycount++;
                        }
                    }
                }

                //Make sure properties are unique
                if (prop[0] == prop[1])
                {
                    prop[1] = 0xff;
                }
                else
                {
                    if (prop[1] == prop[2])
                    {
                        prop[1] = 0xff;
                    }
                }
                if (prop[0] == prop[2])
                {
                    prop[2] = 0xff;
                }

                for (si = 0; si < 8; si++)
                {
                    if (prop[si] != 0xff)
                    {
                        propertycount++;
                    }
                }
                if (propertycount == 0)
                {
                    return false;
                }
                else
                {
                    var propertiesremaining = propertycount - 1;
                    for (si = 0; si < 8; si++)
                    {
                        //loop the properties and turn them into spellnames
                        if (prop[si] != 0xff)
                        {
                            int major = (prop[si] & 0xC0) >> 6;
                            int minor = prop[si] & 0x3F;
                            if (major == 0)
                            {
                                var spell = RunicMagic.SpellList[prop[si]];
                                if (spell.SpellMajorClass == 4)
                                {//if healing? and a golem??
                                    if (critterObjectDat.generaltype(critter.item_id) == 0xF)
                                    {
                                        major = 1; minor = 6;//bouncing???
                                    }
                                }
                            }
                            if (major <= 0)
                            {
                                minor += 0x100;
                            }
                            else
                            {
                                minor += ((major + 0xC0) << 4);
                            }

                            propertystring += GameStrings.GetString(6, minor);
                            if (propertiesremaining >= 2)
                            {
                                propertystring += ", ";
                            }
                            else
                            {
                                if ((propertiesremaining == 1) && (propertycount > 1))
                                {
                                    propertystring += GameStrings.GetString(0x274); //AND
                                }
                            }
                            propertiesremaining--;
                        }
                    }
                }
            }
            return (propertycount > 0);
        }


        /// <summary>
        /// Breaks down the angle in the the facing sector. Clockwise from 0)
        /// </summary>
        /// <param name="angle">Angle.</param>
        static short facing(float angle)
        {
            if ((angle >= -22.5) && (angle <= 22.5))
            {
                return 0;//*AnimRange;//Facing forward
            }
            else
            {
                if ((angle > 22.5) && (angle <= 67.5))
                {//Facing forward left
                    return 1;//*AnimRange;
                }
                else
                {
                    if ((angle > 67.5) && (angle <= 112.5))
                    {//facing (right)
                        return 2;//*AnimRange;
                    }
                    else
                    {
                        if ((angle > 112.5) && (angle <= 157.5))
                        {//Facing away left
                            return 3;//*AnimRange;
                        }
                        else
                        {
                            if (((angle > 157.5) && (angle <= 180.0)) || ((angle >= -180) && (angle <= -157.5)))
                            {//Facing away
                                return 4;//*AnimRange;
                            }
                            else
                            {
                                if ((angle >= -157.5) && (angle < -112.5))
                                {//Facing away right
                                    return 5;//*AnimRange;
                                }
                                else
                                {
                                    if ((angle > -112.5) && (angle < -67.5))
                                    {//Facing (left)
                                        return 6;//*AnimRange;
                                    }
                                    else
                                    {
                                        if ((angle > -67.5) && (angle < -22.5))
                                        {//Facing forward right
                                            return 7;//*AnimRange;
                                        }
                                        else
                                        {
                                            return 0;//*AnimRange;//default
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }


        /// <summary>
        /// When sleeping or other circumstances certain npcs will be returned to their home tiles.
        /// Will take a count of how many npcs of the given general type are hostile or friendly.
        /// </summary>
        /// <param name="obj"></param>
        /// <param name="generaltypes"></param>
        public static void ReturnNPCToHomeTile(uwObject obj, ref int[] generaltypes)
        {
            if (!UWTileMap.ValidTile(obj.tileX, obj.tileY))
            {
                return;
            }
            if (obj.SpawnedCritter_0XD_Bit8 == 0)
            {
                obj.UnkBit_0x19_7 = 0;
                obj.IsAlly = 0;
                obj.UnkBit_0x19_4 = 0;
                obj.UnkBit_0x19_5 = 0;
                obj.UnkBit_0x19_0_likelyincombat = 0;
                obj.UnkBit_0x19_1 = 0;//whether or not the move home succeeds (uw1 CRITTIME.C:158, uw2 CRITTIME.C:156)
                if (_RES != GAME_UW2 || obj.npc_goal != (byte)npc.npc_goals.npc_goal_want_to_talk)
                {//UW1 turns every critter, UW2 all but one waiting to talk (uw1 CRITTIME.C:159, uw2 CRITTIME.C:157-158)
                    obj.heading = (short)(Rng.r.Next(8) & 7);
                }
                var avghit = critterObjectDat.avghit(obj.item_id);
                if (obj.npc_hp < avghit)
                {
                    if (obj.UnkBit_0XD_Bit9_StopHPRegen == 0)
                    {
                        obj.npc_hp = (byte)((obj.npc_hp + avghit) / 2);//half way to the average (uw1 CRITTIME.C:160-161, uw2 CRITTIME.C:159-160)
                    }
                }
                if (obj.UnkBit_0XA_Bit7 == 0)
                {
                    var generaltype = critterObjectDat.generaltype(obj.item_id);
                    switch (obj.npc_attitude)
                    {
                        case 0:
                            generaltypes[generaltype]--;
                            break;
                        case 3:
                            generaltypes[generaltype]++;
                            break;
                    }
                }

                if ((obj.quality != obj.npc_xhome) || (obj.owner != obj.npc_yhome))
                {//go to the home square in quality and owner; npc_xhome and npc_yhome are the square it stands on (uw1 CRITTIME.C:172-192, uw2 CRITTIME.C:171-192)
                    npc.moveNPCToTile(obj, obj.quality, obj.owner);
                }

            }
            else
            {
                //remove temporary spawned npcs
                // DOS frees the critter and everything it carries, Obj_FreeLinkChain (uw1
                // CRITTIME.C:149-150, uw2 CRITTIME.C:147-148). Freeing the critter alone left
                // its inventory allocated and in no list.
                ObjectRemover.RemoveObjectAndContentsFromTile(obj);
            }
        }

    }//end class
}//end namespace