# 🔥 VR Fire Response Training Simulator

An immersive **Virtual Reality Fire Safety Training Simulator** developed with **Unity** for **Oculus Quest 2**.

The simulator allows users to safely practice fire emergency procedures inside a realistic virtual office environment while improving emergency preparedness and fire extinguisher operation skills.

This project was developed as a **Capstone Project**.

---

# 📖 Overview

Traditional fire safety training often relies on theoretical instruction and limited practical exercises.

This project provides a realistic VR training experience where users learn and practice the correct sequence of actions during a fire emergency.

Users are required to:

- Detect a fire
- Activate the alarm
- Call emergency services (102)
- Retrieve a fire extinguisher
- Remove the safety pin
- Extinguish the fire

The simulator provides immediate feedback while maintaining a completely safe training environment.

---

# ✨ Features

- Immersive VR experience using Oculus Quest 2
- Realistic office fire scenario
- Fire and smoke simulation
- Interactive VR environment
- Three training modes
- Performance timer
- Physical fire extinguisher integration using Arduino
- Guided learning mode
- Realistic assessment mode

---

# 🎮 Training Modes

## 🧯 Fire Extinguisher Practice

Focused training on extinguisher operation.

This mode integrates a physical Arduino-based extinguisher prototype equipped with:

- Push Button Module (Safety Pin)
- FSR Pressure Sensor (Trigger)

The extinguisher is attached to the right Oculus controller, allowing real-world movements to control the virtual extinguisher.

---

## 🚨 Realistic Mode

A complete fire emergency scenario without guidance.

The trainee is expected to independently:

- Detect the fire
- Activate the alarm
- Call emergency services
- Retrieve the extinguisher
- Extinguish the fire

---

## 📚 Guided Mode

Provides real-time instructions throughout the simulation.

Hints are displayed beside the user's left hand and guide the trainee through each required step.

---

# 🛠 Technologies

- Unity
- C#
- Oculus Quest 2
- Oculus Integration SDK
- Arduino
- FSR Sensor
- Push Button Module

---

# 🏗 System Architecture

The simulator consists of four main layers:

- VR User Layer
- VR Application Layer
- Application Logic Layer
- Hardware Integration Layer

The hardware layer communicates with Unity to synchronize the physical extinguisher with its virtual counterpart.

---

# 📂 Project Structure

```
Assets/
│
├── Scenes/
│   ├── Main Menu
│   ├── Instructions
│   └── Simulation
│
├── Scripts/
│
├── Prefabs/
│
├── Materials/
│
├── Audio/
│
├── Models/
│
└── Particles/
```

---

# ⚙ Hardware

The physical extinguisher prototype consists of:

- Arduino
- FSR Pressure Sensor
- Push Button Module
- Physical extinguisher housing

The Arduino continuously transmits sensor information to Unity, allowing real-world extinguisher interaction inside the VR simulation.

---

# 📸 Screenshots
***********WILL BE ADDED SOON*****************
## Main Menu

> SOON

---

## Instruction Screen

> SOON

---

## Fire Simulation

> SOON

---

## Guided Mode

> SOON

---

## Arduino Fire Extinguisher

> SOON

---

# 🚀 Running the Project

## Requirements

- Unity (recommended project version)
- Oculus Quest 2
- Oculus Integration SDK
- Arduino IDE (for Practice Mode)

## Steps

1. Clone the repository.
2. Open the project in Unity.
3. Connect Oculus Quest 2.
4. Upload the Arduino sketch (Practice Mode only).
5. Build and run the application.

---

# 🔮 Future Improvements

- Additional fire scenarios
- Multiplayer training
- Performance scoring system
- User profiles
- Database integration
- Cloud synchronization
- Voice interaction
- Adaptive training difficulty

---

# 👥 Authors

This project was developed as a joint Capstone Project.

**Developed by:**

- Sa (Scylla aka Le Vu)

---

# 📄 License

This project was developed for academic purposes as part of a Computer Science Capstone Project.
