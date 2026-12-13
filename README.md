# SHADOW PROTOCOL

A third-person, Android-first tactical action game.

## Technology

- Unity 6 project
- Universal Render Pipeline (URP) target
- C# gameplay code compiled for Android with IL2CPP
- ARM64 Android builds
- C++ Android native plugins only when profiling proves a native implementation is needed

## Project status

This repository is being initialized. The first milestone is a playable third-person Android vertical slice, not a finished game.

### Initial target

- Android first
- Third-person camera
- Touch controls and optional keyboard/mouse controls for editor testing
- Scalable quality settings for lower-end Android devices
- Profile CPU, GPU, memory, thermal behaviour and frame pacing on real devices

## Open in Unity

1. Install a Unity 6 editor with Android Build Support, Android SDK & NDK Tools, and OpenJDK.
2. Clone this repository.
3. Open the repository folder from Unity Hub.
4. Allow Unity to resolve packages and import assets.

## Build target

Android, ARM64 (IL2CPP). Build settings and minimum Android API level will be finalized against the actual target-device test matrix.

## Game direction

The campaign follows Francis Jusu through the Kambara conspiracy and the Shadow Protocol command network. Planned missions:

1. Broken Arrow
2. Ghost Town
3. Black Vault
4. No Way Back
5. Shadow Protocol

Three story endings are planned. Story content and mission implementation will be added incrementally and tested in playable builds.
