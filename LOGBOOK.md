# DharohAR Logbook

One entry per step. The last entry is the current phase and step.

Unity editor: `~/Unity/Hub/Editor/6000.3.23f1/Editor/Unity` (Linux).

### [Phase 1 / Step 1] Repo scaffolding - done
- What changed: `LOGBOOK.md`, `HANDOFF.md`, Unity `.gitignore` (with `Logs/`, `TestResults/`, `backend/.env`), folder layout under `Assets/_Project/` and `Assets/Plugins/Android/`, `Assets/StreamingAssets/Sites/temple1/`. Opened the "Human tasks" issue (#1) and the Phase 1 issue (#2).
- Decisions locked in: Unity **6000.3.23f1 (Unity 6.3) with URP** instead of 2022.3.62f3 Built-In. It's the only editor installed and the project was created with it. That means AR Foundation / ARCore **6.x** (the 5.2 line belongs to 2022.3), and the URP renderer needs the AR Background renderer feature.
- Deviations from the plan: Unity version and render pipeline (above). The old DharohAR repo no longer exists (this repo took its name), so its GLB chunks and logo can't be copied. I'll generate simple placeholder GLBs with the same names in Step 4.
- Open questions / follow-ups: original GLBs and logo, if I still have them locally (Human tasks #1).
- Verified by: n/a (docs and folders only).
