# Menu summary spacing

Native inspection of the 1280×800 English quick menu showed the two-line match summary touching the utility buttons. The start button and summary moved up eight layout pixels, and the summary region increased from 26 to 34 pixels. Font size and utility controls are unchanged.

The rebuilt menu-render/menu-fit-render audit exited 0 and captured both languages at 1280×800, 1920×1080 and 1920×810. The new 1280×800 English screenshot was inspected: the second summary line has visible clearance above Advanced settings and Quit. Quick/advanced switching and quit cancellation also passed. Evidence: `menu-spacing.log`. PNGs remain local in /private/tmp/ra7-menu-spacing, outside Git.

The preceding native overlay run produced settings, manual and provider captures; the provider screenshot was inspected for readable fields. Debrief captures ran separately because the menu audit branch returns early. These additional screenshots are not a claim of complete subjective UI acceptance. No gameplay behavior changed.
