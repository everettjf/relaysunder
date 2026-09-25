# Trackpad camera input

The battlefield now handles Godot InputEventPanGesture for two-finger panning and InputEventMagnifyGesture for cursor-anchored pinch zoom. Zoom retains the existing 0.75–2.5 limits. Gesture positions over the resource header, sidebar, lower HUD or minimap do not alter the battlefield camera. Existing modal input handling also applies. Keyboard and middle-drag navigation remain available.

The UI audit sends gesture events through the game's actual unhandled-input path and verifies pan displacement, pinch anchoring, HUD/minimap exclusion, and rejection of a nonfinite pinch factor. Archive verification now requires TRACKPAD_CAMERA_OK.

This is event-level validation, not physical Mac trackpad acceptance. Native gesture feel, device settings, inertia and sensitivity still require a hardware play session. The built-in field manual documents the new controls.

Independent archive verification passed 609 self-tests, packaged trackpad/UI assertions, six tutorial cases and naval training, plus archive integrity/signature checks.
