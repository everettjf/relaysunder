# audit_landscape_compression.gd — Compare original landscape image payloads with
# editor-only GPU compression; never changes source assets or import settings.
# Read Assets/Terrain/Landscape/README.md first. Run from the project root with
# Godot --headless --path . --script tools/audit_landscape_compression.gd.
# Outputs decoded comparison images and JSON to .build-cache/landscape-compression.
# Payload sizes are not measured GPU residency. Native rendering/picking review
# remains necessary before choosing an import format for production.
extends SceneTree

func _initialize():
    var output = ProjectSettings.globalize_path("res://.build-cache/landscape-compression")
    var status = DirAccess.make_dir_recursive_absolute(output)
    if status != OK:
        push_error("Cannot create compression audit output: " + str(status))
        quit(1)
        return
    var results = []
    for atlas_name in ["trees", "buildings"]:
        # Source pixels, never the decoded production compressed texture: otherwise
        # a later run would compare two recompressions instead of original quality.
        var source_path = ProjectSettings.globalize_path("res://Assets/Terrain/Landscape/" + atlas_name + ".png")
        var original = Image.load_from_file(source_path)
        if original == null or original.is_empty():
            push_error("Missing original landscape atlas: " + atlas_name)
            quit(1)
            return
        original.fix_alpha_edges()
        original.generate_mipmaps()
        status = original.save_png(output + "/" + atlas_name + "-original.png")
        if status != OK:
            quit(1)
            return
        for mode in [Image.COMPRESS_S3TC, Image.COMPRESS_BPTC]:
            # GetImage can expose shared image data in a headless importer. Each
            # candidate must start from a deep copy, never the prior candidate.
            var candidate = original.duplicate() as Image
            status = candidate.compress(mode)
            var record = {"atlas": atlas_name, "mode": mode, "status": status,
                "format": candidate.get_format(), "width": candidate.get_width(),
                "height": candidate.get_height(), "mipmaps": candidate.has_mipmaps(),
                "source_payload_bytes": original.get_data().size(),
                "candidate_payload_bytes": candidate.get_data().size()}
            if status != OK:
                push_error("Compression unavailable: " + JSON.stringify(record))
                quit(1)
                return
            status = candidate.decompress()
            if status == OK:
                status = candidate.save_png(output + "/" + atlas_name + "-" + str(mode) + ".png")
            if status != OK:
                push_error("Cannot save decoded candidate: " + str(status))
                quit(1)
                return
            results.append(record)
            print("COMPRESSION_TRIAL ", JSON.stringify(record))
    var report = FileAccess.open(output + "/payloads.json", FileAccess.WRITE)
    if report == null:
        push_error("Cannot write compression report")
        quit(1)
        return
    report.store_string(JSON.stringify(results, "  ") + "\n")
    report.close()
    quit()
