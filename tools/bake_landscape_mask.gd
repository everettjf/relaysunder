# bake_landscape_mask.gd — Bake the original building alpha into a CPU BitMap.
# Read Landscape/README.md first. Run with the editor binary from the project root:
# Godot --headless --path . --script tools/bake_landscape_mask.gd.
# Rewrites buildings-mask and waterfront-mask resources and metadata; never derives interaction data from lossy
# imported textures. Full bit comparison checks the resource round trip before exit.
extends SceneTree

func _initialize():
    for atlas in ["buildings", "waterfront"]:
        if not bake(atlas):
            quit(1)
            return
    quit()

func bake(atlas: String) -> bool:
    var base = "res://Assets/Terrain/Landscape/"
    var source_path = ProjectSettings.globalize_path(base + atlas + ".png")
    var image = Image.load_from_file(source_path)
    if image == null or image.is_empty():
        push_error("Cannot read original building atlas")
        return false
    var mask = BitMap.new()
    mask.create_from_image_alpha(image, 0.15)
    var status = ResourceSaver.save(mask, base + atlas + "-mask.res", ResourceSaver.FLAG_COMPRESS)
    if status != OK:
        push_error("Cannot save building mask: " + str(status))
        return false
    var restored = ResourceLoader.load(base + atlas + "-mask.res", "BitMap", ResourceLoader.CACHE_MODE_IGNORE) as BitMap
    if restored == null or restored.get_size() != mask.get_size():
        push_error("Building mask resource dimensions changed")
        return false
    for y in range(image.get_height()):
        for x in range(image.get_width()):
            if restored.get_bit(x,y) != mask.get_bit(x,y):
                push_error("Building mask resource changed a bit")
                return false
    var metadata = {"schema":1,"source":atlas + ".png","threshold":0.15,
        "width":image.get_width(),"height":image.get_height(),
        "sourceSha256":FileAccess.get_sha256(source_path),
        "maskSha256":FileAccess.get_sha256(base + atlas + "-mask.res"),
        "opaquePixels":mask.get_true_bit_count()}
    var file = FileAccess.open(base + atlas + "-mask.json", FileAccess.WRITE)
    if file == null:
        push_error("Cannot save building mask provenance")
        return false
    file.store_string(JSON.stringify(metadata,"  ") + "\n")
    file.close()
    print("LANDSCAPE_MASK_OK ",JSON.stringify(metadata))
    return true
