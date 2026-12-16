# MarrowFood 0.8.2 — experimental test checklist

Do not install the code-only CI artifact as a complete mod. It contains the real compiled code if CI succeeds, but no spawnable content. The full Quest ZIP must contain the code DLL and the Android pallet. This is not an APK.

Prerequisites: a legitimate BONELAB Patch 6 installation on Quest 3, a compatible already-installed LemonLoader and BoneLib, and a backup of your existing mod setup. PC reference compilation is not proof of Quest compatibility.

With the complete archive, place CodeMod/Mods/MarrowFood.dll in the installed loader's code-mod Mods directory; place the ContentMod/roxas458.MarrowFood directory in the game's content Mods directory. Confirm paths for the installed loader rather than mixing DLLs with content. Restart the game. Remove both additions if startup fails.

Test in a normal sandbox: all nine items appear and spawn, grip with either hand, consume each food in three approaches, verify sound/crumbs, independently open and close each captive cap, pour each drink into stationary and held cups, test mixing/overflow/drinking, compare full and empty weight, inspect both eyes and tilt, respawn objects and reload a level. Report game/loader/BoneLib versions, test item and actions, whether reproducible, and MarrowFood diagnostic/log excerpts. Remove account or device identifiers before sharing. Note FPS and visual issues; managed heap is not total device memory.

No test result has yet been obtained on Quest 3.