# DharohAR Logbook

One entry per step. The last entry is the current phase and step.

Unity editor: `~/Unity/Hub/Editor/6000.3.23f1/Editor/Unity` (Linux).

### [Phase 1 / Step 1] Repo scaffolding - done
- What changed: `LOGBOOK.md`, `HANDOFF.md`, Unity `.gitignore` (with `Logs/`, `TestResults/`, `backend/.env`), folder layout under `Assets/_Project/` and `Assets/Plugins/Android/`, `Assets/StreamingAssets/Sites/temple1/`. Opened the "Human tasks" issue (#1) and the Phase 1 issue (#2).
- Decisions locked in: Unity **6000.3.23f1 (Unity 6.3) with URP** instead of 2022.3.62f3 Built-In. It's the only editor installed and the project was created with it. That means AR Foundation / ARCore **6.x** (the 5.2 line belongs to 2022.3), and the URP renderer needs the AR Background renderer feature.
- Deviations from the plan: Unity version and render pipeline (above). The old DharohAR repo no longer exists (this repo took its name), so its GLB chunks and logo can't be copied. I'll generate simple placeholder GLBs with the same names in Step 4.
- Open questions / follow-ups: original GLBs and logo, if I still have them locally (Human tasks #1).
- Verified by: n/a (docs and folders only).

### [Phase 1 / Step 2] Packages and XR Plug-in Management - done
- What changed: `Packages/manifest.json` adds AR Foundation 6.3.5, ARCore XR Plugin 6.3.5, XR Management 4.5.3, glTFast 6.14.1, Newtonsoft JSON 3.2.2 (Input System, Test Framework and uGUI were already there; in Unity 6, TextMeshPro ships inside `com.unity.ugui`). Removed template packages I don't use (Visual Scripting, Multiplayer Center, Collab, AI Navigation). `Assets/_Project/Editor/XrSetup.cs` enables the ARCore loader for Android (init on start) and sets ARCore to Required. Runtime assembly `DharohAR` and editor assembly `DharohAR.Editor`. `Tools/unity.sh compile|setup|test` wraps the batchmode commands.
- Decisions locked in: AR Foundation/ARCore 6.3.5 (Unity 6 line). Runtime code lives in one assembly `DharohAR`, editor tools in `DharohAR.Editor`.
- Deviations from the plan: AR Foundation/ARCore 6.3.5 instead of 5.2 (Unity 6 project, see Step 1).
- Open questions / follow-ups: none.
- Verified by: batchmode setup run, zero `error CS`.
