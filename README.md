<div align="center">

# Ember Route XR

### Fire response and evacuation training in virtual reality

Practice responding to an indoor fire, using the appropriate extinguisher, and finding the marked exit in a Unity simulation.

![Unity 6](https://img.shields.io/badge/Unity-6000.6.7f1-222c37?logo=unity)
![OpenXR](https://img.shields.io/badge/XR-OpenXR-5965f2)
![Meta Quest 2](https://img.shields.io/badge/Device-Meta%20Quest%202-1877f2)

</div>

---

## About

Ember Route XR is an educational fire-response simulator built with Unity. It runs in desktop Play Mode and supports Meta Quest 2 headset builds through OpenXR. The active build scene is `Assets/Scenes/mainScene.unity`.

> For educational use. This simulation does not replace certified fire-safety training or emergency-services guidance.

## Training experience

| Assess the scene | Respond to the fire | Evacuate |
| --- | --- | --- |
| Find hazards and follow task guidance. | Handle an extinguisher and apply its agent to a fire. | Follow the guidance to the signed emergency exit. |

The project includes fire and smoke systems, extinguisher interactions, task guidance, and success/failure outcomes.

## Controls

### Meta Quest 2

| Input | Action |
| --- | --- |
| Left thumbstick | Move |
| Right thumbstick left/right | Turn |
| Right thumbstick up/down | Raise or lower the viewpoint for seated play |
| Grip and trigger | Interact with supported objects |
| Configured menu button | Toggle the wrist/task interface |

### Desktop Play Mode

| Input | Action |
| --- | --- |
| `W` `A` `S` `D` | Move |
| Hold right mouse button + move mouse | Look around |
| `E` / `Q` | Raise / lower the desktop rig |
| `R` | Pull the extinguisher pin |
| Hold `Space` or `Alt` | Spray the extinguisher |

## Get started

### Requirements

- Unity **6000.6.7f1**
- Unity Android Build Support, including Android SDK, NDK, and OpenJDK
- Meta Quest 2 with Developer Mode enabled for USB deployment
- USB data cable and approval of the USB debugging prompt on the headset

### Open in Unity

```bash
git clone https://github.com/Eclipse3108/Ember-Route-XR.git
```

Open the cloned folder in Unity Hub with **6000.6.7f1**. Wait for asset import and script compilation. For desktop testing, open `Assets/Scenes/mainScene.unity` and enter Play Mode.

### Build for Quest 2

1. Connect the headset over USB and accept the USB debugging prompt if it appears.
2. Open **File → Build Profiles**, select **Android**, and confirm `Assets/Scenes/mainScene.unity` is enabled.
3. In **Project Settings → XR Plug-in Management → Android**, enable **OpenXR** and keep the Oculus Touch interaction profile enabled.
4. Select the Quest 2 under **Run Device**, then choose **Build And Run**.
5. If the app installs without launching, open it from the headset's Library.

## Technology

- **Engine:** Unity 6000.6.7f1
- **XR:** OpenXR, XR Interaction Toolkit 3.6.1
- **Rendering:** Universal Render Pipeline 17.6.0
- **Target headset:** Meta Quest 2
- **Project code:** C#

## Arduino note

`ArduinoInputHandler` supports serial input in non-Android builds. Its serial path is disabled on Android, so the Quest 2 build does not connect to Arduino through this component. Desktop serial use requires compatible hardware/firmware and a configured port.

## Troubleshooting

- **Quest is missing from Run Device:** check the data cable, Developer Mode, and USB debugging prompt, then refresh the device list.
- **App opens to a black screen:** confirm OpenXR is enabled for Android and the main scene is included in Build Profiles. Review Unity Console and Android Logcat for startup errors.
- **Controllers or interactions do not respond:** check tracking in the Quest home environment, the Oculus Touch interaction profile, and the scene's XR Origin/interactors.

## Project structure

```text
Assets/          Scenes, scripts, prefabs, settings, and XR assets
Packages/        Unity package manifest and lock file
ProjectSettings/ Editor, build, and XR configuration
```

## License

No open-source license is currently included. Contact the project owner before redistributing or reusing this project.
