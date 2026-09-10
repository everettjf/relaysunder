# Main menu visual review — 2026-09-10

The main menu now uses an original generated coastal battlefield, with land armor, drones, aircraft, naval vessels and an imagined photon-defense structure. A slate panel protects text contrast; gameplay HUD elements are hidden in the menu and restored during a match. The source raster is 1672 × 941, scaled with preserved aspect ratio to cover the display; this is not a claim of native 4K source detail.

The built-in image generation tool was used without reference imagery. The full prompt and provenance are retained at Assets/Menu/frontier-menu-v1.prompt.txt and Assets/Menu/PROVENANCE.md. The asset inventory includes the original PNG hash.

Native captures were inspected at 3840 × 2160 and 1920 × 810. The menu-fit audit also captured 1600 × 1000 and 1600 × 900, verified the menu remains within the viewport, and confirmed battle HUD visibility is off. Runtime output reported MENU_RENDER_OK, without engine errors. Local captures are under /private/tmp/ra7-menu-release (not portable repository artifacts).

The source UI lifecycle audit passed start, leave/cancel, rematch and result-to-menu paths. Its shutdown retains the existing four-ObjectDB warning; it is not a zero-warning claim. Full candidate package acceptance remains separate.

The final macOS application repeated the native menu-fit audit successfully after export (release-package-menu.log). All six packaged maps also passed native opening/paid-base/overview captures, minimap corners and camera bounds (release-package-maps.log).
