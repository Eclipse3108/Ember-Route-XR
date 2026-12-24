# Ember Route XR

**A Unity-based fire response and evacuation training simulator for Meta Quest 2 and desktop Play Mode.**

Ember Route XR recreates a fire emergency in an indoor environment. Trainees can locate hazards, use fire extinguishers, manage smoke exposure, and reach the marked emergency exit. The project uses Unity's XR Interaction Toolkit and OpenXR for headset builds.

> This is an educational simulation. It is not a substitute for certified fire-safety training or emergency-services guidance.

## Features

- VR support for Meta Quest 2 through OpenXR
- Desktop Play Mode fallback for development and testing
- Controller-based XR locomotion and turning
- XR hand and object interaction, including fire-extinguisher handling
- Fire, extinguisher-agent, and smoke systems
- In-simulation task guidance and success/failure outcomes
- Optional Arduino serial input path for desktop use

## Controls

### Meta Quest 2

- **Left thumbstick:** move
- **Right thumbstick left/right:** turn
- **Right thumbstick up/down:** raise or lower the viewpoint for seated play
- **Grip and trigger:** interact with objects and operate supported interactions
- **Configured menu button:** toggle the in-game wrist/task interface

Exact interaction prompts can vary by scene and object.

### Desktop Play Mode

- **W/A/S/D:** move
- **Hold right mouse button and move mouse:** look around
- **E/Q:** raise or lower the desktop rig
- **R:** pull the extinguisher pin
- **Hold Space or Alt:** spray the extinguisher

The desktop fallback is intended for editor testing; XR input and tracking require a supported headset runtime.

## Requirements

- Unity **6000.6.7f1**
- Android Build Support for Unity, including Android SDK, NDK, and OpenJDK
- Meta Quest 2 with Developer Mode enabled for USB deployment
- USB data cable and permission to allow USB debugging on the headset
- OpenXR and XR Interaction Toolkit packages, included in the project manifest

## Open and run in Unity

1. Clone this repository:

   ```bash
   git clone https://github.com/Eclipse3108/Ember-Route-XR.git
   ```

2. In Unity Hub, open the cloned project with Unity **6000.6.7f1**.
3. Allow Unity to finish importing assets and compiling scripts.
4. For desktop testing, open `Assets/Scenes/mainScene.unity` and enter Play Mode.

The current build settings enable `Assets/Scenes/mainScene.unity` as the build entry scene.

## Build and run on Meta Quest 2

1. Connect the Quest 2 by USB, put on the headset, and accept the USB debugging prompt if it appears.
2. In Unity, open **File → Build Profiles** and select **Android**.
3. In **Project Settings → XR Plug-in Management → Android**, enable **OpenXR**. Keep the OpenXR interaction profile configured for Oculus Touch controllers.
4. Confirm that `Assets/Scenes/mainScene.unity` is enabled in the build scene list.
5. Select the Quest 2 under **Run Device**, then choose **Build And Run**.
6. If Unity installs the app but does not launch it, open the installed app from the headset's Library.

## Arduino input

`ArduinoInputHandler` contains a serial input path for non-Android builds. The script explicitly disables this serial path on Android, so a Quest 2 build does not connect to the Arduino through this component. Desktop serial use requires a configured port and compatible hardware/firmware.

## Project layout

```text
Assets/
├── Scenes/       Unity scenes; mainScene.unity is the enabled build scene
├── Scripts/      Simulation, interaction, fire, smoke, and XR logic
├── Prefabs/      Reusable scene objects and interactables
├── Settings/     Render pipeline and project assets
└── XR/           XR configuration assets
Packages/         Unity package manifest and lock file
ProjectSettings/  Unity editor, build, and XR project settings
```

## Troubleshooting

- **Headset not listed as a run device:** check the USB cable, Developer Mode, and the USB debugging prompt; then refresh the Run Device list.
- **Black screen after launch:** verify that OpenXR is enabled for Android and that the enabled build scene is present in Build Profiles. Check Unity and Android Logcat for startup errors.
- **Controllers or interactions unavailable:** verify tracking in the Quest home environment, then check the OpenXR Oculus Touch interaction profile and the scene's XR Origin and interactors.

## License

No open-source license is currently included. Contact the project owner before redistributing or reusing the project.
