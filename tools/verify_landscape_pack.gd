# verify_landscape_pack.gd — Check exported landscape resources in an empty project.
# Read tools/README.md and LandscapeRenderer.cs first. Run with Godot --headless
# --path <empty project> --script <absolute script path> -- <absolute pack path>.
# The empty project prevents missing packaged resources falling back to the checkout.
# Mounts only the supplied local pack, reads metadata/textures/mask, and exits nonzero
# on failure. Does not start gameplay, sign an app, or write resource files.
extends SceneTree

func fail(message: String):
    push_error(message)
    quit(1)

func _initialize():
    var root = "res://Assets/Terrain/Landscape/"
    var args = OS.get_cmdline_user_args()
    if args.size() != 1:
        fail("Expected one absolute resource pack path")
        return
    if FileAccess.file_exists(root + "trees.json") or ResourceLoader.exists(root + "trees.png"):
        fail("Run from an empty project; source resource fallback would invalidate this check")
        return
    if not ProjectSettings.load_resource_pack(args[0]):
        fail("Cannot mount resource pack: " + args[0])
        return
    for atlas_name in ["trees", "buildings"]:
        var metadata = JSON.parse_string(FileAccess.get_file_as_string(root + atlas_name + ".json"))
        if not metadata is Dictionary:
            fail("Missing or invalid packaged metadata: " + atlas_name)
            return
        var texture = load(root + atlas_name + ".png") as Texture2D
        if texture == null:
            fail("Missing packaged texture: " + atlas_name)
            return
        var expected = Vector2(metadata["frame"] * metadata["columns"], metadata["frame"] * metadata["rows"])
        if texture.get_size() != expected:
            fail("Packaged texture/metadata size mismatch: " + atlas_name)
            return
        print("PACKAGED_ATLAS_OK ", atlas_name, " ", texture.get_size(), " metadata_sha256=", FileAccess.get_sha256(root + atlas_name + ".json"))
    var mask = load(root + "buildings-mask.res") as BitMap
    if mask == null or mask.get_size() != Vector2i(2048, 4096) or mask.get_true_bit_count() <= 0:
        fail("Missing or empty packaged building occlusion mask")
        return
    print("LANDSCAPE_PACK_OK textures, metadata and occlusion mask loaded without checkout fallback")
    quit(0)
