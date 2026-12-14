# Git Field Guide AR

A Unity 6 + AR Foundation learning app for **Topic 10: Version control with Git**. The app teaches Git through five short, interactive modules and places lightweight, generated Git diagrams on real surfaces using ARCore.

## The five modules

1. **Working tree and staging** - move a file from an edit to a reviewed snapshot.
2. **Commit history** - follow parent links and compare snapshots.
3. **Branches** - create a branch, move `HEAD`, and predict which pointer advances.
4. **Merge conflicts** - inspect competing edits, choose a resolution, and record the merge.
5. **Remotes and pull requests** - connect a remote, push a branch, review, and update local history.

Each lesson has an objective, plain language explanation, a current Git command or snippet, three synchronized AR states, and a challenge. The 20-question bank provides separate ten-question local pre- and post-quizzes. Scores are stored in `PlayerPrefs` on the device. No name, account, or analytics data is collected.

## Scene setup

The scene and lesson data are generated inside the Unity Editor:

1. Open this project in **Unity 6000.6.8f1**.
2. Wait for package import and script compilation to finish.
3. Open `Assets/Scenes/SampleScene.unity`; it is preconfigured with the AR Starter Assets XR Origin and AR Session, and the Git learning controller is attached. On Play in the Unity Editor, the starter template overlay is hidden and a scaled, animated Git exhibit is previewed in front of the camera.
4. Optionally select **Git AR > Build Learning Scene** to generate a clean standalone learning scene and make it the enabled build scene.
5. In **File > Build Profiles**, select Android and install Android Build Support, SDK/NDK tools, and OpenJDK through Unity Hub if prompted.
6. Connect an ARCore-supported Android phone, enable USB debugging, and build/run. Or build an APK from Build Profiles.

The scene uses the installed AR Starter Assets XR Origin prefab (camera, plane detection, and raycasting), plus AR Session. The setup command enables the Android ARCore loader, portrait layout, ARM64, API 26+, and a unique application ID.

## How to use

- In the Unity Editor, Play shows a 3D exhibit preview even without AR tracking. On an Android ARCore phone, move slowly in good light and tap a detected floor or table to create and place the full-scale model.
- Choose a lesson tab. Use **Back** and **Next step** to step the model and current command together.
- Each step animates the exhibit: pieces reveal in sequence, a file/commit/remote packet travels between locations, and the active commit pulses. Drag directly on the model to move it over detected surfaces. **Move model** enters a mode where you can tap a new surface to reposition it. Drag empty space to rotate; pinch with two fingers to resize. Tap the model to advance staging or toggle the lesson layer.
- Finish each module's challenge. Use **Pre-quiz** before learning and **Post-quiz** afterward. **Read aloud** uses device text-to-speech when the Android engine is available; the same narration is always shown as captions.
- Keep the phone in a safe area and maintain awareness of people and objects around you.

## Models and content provenance

The exhibit is generated from optimized Unity primitives at runtime: file card, working-tree platform, staging tray, repository, commit nodes, parent links, branch rails, HEAD marker, merge node, conflict marker, remote repository, and pull-request card. No third-party art/audio assets are bundled. The explanatory Git commands and models are original teaching content; cite the Unity, AR Foundation, and ARCore documentation consulted when preparing your report.

## Before evaluation or release

- Verify the app on an ARCore phone. Device support, camera permission, plane tracking, device TTS voice availability, frame rate, package size, and background/low-light behavior depend on the target device.
- Ask the module lecturer to review technical accuracy and quiz answers.
- Obtain consent before collecting anonymous learner study results. Recruit at least eight learners, administer equivalent pre/post questions, and record SUS responses separately; the app does not collect study data.
- The project supplies a functional learning prototype, not fabricated user-study results, a signed release, a privacy-policy website, 3D source-model files, or a submission report.
