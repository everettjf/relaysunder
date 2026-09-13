# Packaged application focus check

Runtime `f340887`. CUA opened the actual local app bundle, raised its exposed window, and clicked Start skirmish. The menu accepted the click and Frontier Expanse started. In the 1366×768 captured view, clicking the battlefield left edge at (2,400) left the base and terrain at the same screen coordinates while the running match continued. This does not certify edge scrolling. CUA event delivery and AX Raise are not proof that Godot reports window focus.

The unattended player subsequently lost at 03:34. The results screen and return-to-menu interaction worked. This was an input diagnostic, not a balance or performance match. Existing saved Chinese language preferences were preserved.

The quit confirmation was exercised; querying the app again through CUA can relaunch it, so the resulting instance was identified by its exact bundle executable and stopped separately. No active gameplay was retained. Avoid using post-quit app observation as proof the old process never exited.

No gameplay or focus guard changes were made. Together with the current native audit's explicit focus prerequisite failure, this leaves the real desktop focus/input gate open. A directly focused user desktop test remains necessary unless the environment can grant focus. Continue independent mixed-force and presentation work without repeating this same activation attempt.
