# Native menu keyboard check

The packaged a66c652 application was opened and operated through native computer-use input. After a mouse click established focus on the page switch, Return switched back to Quick Start; Tab moved to Quit and Return opened the confirmation. However, the focused light button's text was almost invisible: the theme omitted `font_focus_color`.

The source theme now explicitly supplies focus text for buttons, option buttons, check controls and the orange primary action. After a successful build (six existing warnings) and a fresh game restart, the same native interaction visibly retained dark, readable Quit text with a teal focus outline. Shift+Tab returned to the page switch and Return changed Advanced to Quick Start. Tab/Return then opened the quit dialog and Return exited; the game process returned exit code 0.

This is a bounded interactive check, with one initial mouse click to establish app/button focus. It does not prove a mouse-free launch-to-match path, every popup's navigation, or gamepad support. Screenshots were inspected in the conversation. The existing dist package predates the focus-color correction; rebuild before claiming it includes this repair.
