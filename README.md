# SHADOW PROTOCOL

A third-person, Android-first tactical action game.

## Technology

- Unity 6.0 (6000.0.23f1)
- Universal Render Pipeline (URP)
- C# gameplay code compiled for Android with IL2CPP
- ARM64 Android target
- C++ Android native plugins only when profiling proves a native implementation is needed

## Create the first playable test scene

1. Install Unity **6000.0.23f1** with Android Build Support, Android SDK & NDK Tools, and OpenJDK.
2. Clone this repository and open it in Unity Hub.
3. Wait for Unity to import scripts and resolve packages.
4. In the Unity menu choose **SHADOW PROTOCOL → Build Broken Arrow Prototype Scene**.
5. Open `Assets/Scenes/BrokenArrow_Prototype.unity` if it is not already open.
6. Press Play to test the greybox prototype.

The scene builder creates a test ground, concrete cover, ruined wall sections, road barricades, scattered rubble, player, follow camera, enemy, combat components, extraction zone and touch HUD. Francis has a lightweight procedural tactical character rig with a carbine model and walk/aim poses; this is a greybox visual, not a final character asset or motion-capture animation. It saves generated materials as reusable assets so scene references persist after the editor saves. Player shots have a short tracer, generated prototype gunshot audio, a brief muzzle flash and a visible impact marker; the scout briefly flashes when damaged. The first mission objective is to eliminate the Dominion Force scout and then reach the green extraction zone. A mission HUD displays objective progress, health and ammunition.

This is a functional greybox foundation, not final art or a complete mission. The environment geometry is deliberately lightweight primitives and should be replaced with optimized production assets later.

## Prototype controls

- Desktop editor: WASD / arrow keys to move, left mouse button to fire, R to reload.
- Android: on-screen directional buttons, hold SPRINT while moving forward, AIM, FIRE, RELOAD, SWITCH, CROUCH and COVER. Drag on the right half of the screen to rotate the third-person camera.
- The Dominion Force scout uses a lightweight procedural visual rig with walk cycles, aiming posture, firing recoil and a death pose. It follows a patrol route, detects the player within its awareness range, checks line of sight while ignoring its own colliders, fires ranged attacks and uses a stronger close-range attack. This is procedural prototype animation, not a retargeted motion-capture or imported humanoid animation system. If Francis is eliminated, a defeat screen pauses the mission and offers a restart.
- Eliminate the scout before entering the extraction zone. The prototype weapon uses a hitscan ray; tracer and impact visuals are feedback, not simulated ballistic projectiles.

## Android build target

Android ARM64 with IL2CPP. Use the Android Build Support modules installed with the selected Unity editor. Set quality and rendering options after profiling on actual target devices.

## Campaign direction

The campaign follows Francis Jusu through the Kambara conspiracy and the Shadow Protocol command network. Planned missions:

1. Broken Arrow
2. Ghost Town
3. Black Vault
4. No Way Back
5. Shadow Protocol

Three story endings are planned. Mission content will be implemented incrementally and verified in playable builds.

## Current verification status

Repository files are committed. The weapon tracer/audio/muzzle flash/impact, enemy damage flash, procedural scout animation and player visual rig are implemented in code, but Unity editor compilation, scene generation, APK build, and physical-device performance tests have not yet been run. The generated shot sound is a temporary procedural effect, not final recorded audio. Do not treat the prototype as release-ready.

## Automated Android build on GitHub

The repository includes a GitHub Actions workflow at `.github/workflows/android-build.yml`.
It generates the Broken Arrow prototype scene in Unity batch mode and builds an ARM64
IL2CPP Android APK. The workflow runs on pushes affecting game source/project files or
can be started manually from the Actions tab.

### One-time Unity license setup

GitHub-hosted runners need a valid Unity license. Add the license file contents as a
repository Actions secret named `UNITY_LICENSE`:

1. In the repository, open **Settings → Secrets and variables → Actions**.
2. Select **New repository secret**.
3. Set the name to `UNITY_LICENSE` and paste the contents of your valid Unity
   license file (`.ulf`) as the value.
4. Save the secret, then open **Actions → SHADOW PROTOCOL Android Build → Run workflow**.

The workflow uploads `ShadowProtocol-BrokenArrow-Android-APK` as an artifact when the
build succeeds. Download it from the completed workflow run's **Artifacts** section.
If the secret is missing or invalid, Unity cannot be licensed and the build will fail;
the workflow does not bypass Unity licensing.

A successful CI build verifies Unity batch compilation and APK packaging. It does not
verify touch feel, frame rate, thermal behavior, or gameplay on a physical Android device.
