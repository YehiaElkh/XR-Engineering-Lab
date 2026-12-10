# TP5 – Unity Supervision

### User Interface · Voice Commands · Spatialized Audio

Development of a multimodal supervision system for a simulated mobile robot (AMR) using Unity 6.3.

## Overview

This project implements a supervision interface combining graphical controls, voice commands, visual feedback, spatialized audio, and safety mechanisms.

### Main Features

- **HUD:** Robot status, control buttons, event log, and settings panel.
- **Voice Commands:** French voice recognition using Vosk and microphone input.
- **Visual Feedback:** Status indicators, warning beacon, and emergency overlay.
- **3D Spatialized Audio:** Motor, movement, warning, and collision sounds.
- **Safety Management:** Distance monitoring, collision detection, emergency stop, and reset conditions.
- **Command Synchronization:** Command execution, latency simulation, and state feedback.

## Technologies

- Unity 6.3
- C#
- Vosk Speech Recognition
- Python 3 (audio generation tool)
- UDP / JSON
- Ubuntu 22.04

## Project Structure

```text
TP05-Unity-Supervision/
├── Documentation/
│   └── Rapport_TP5_Yahya_Elkhoulati.pdf
├── Screenshots/
│   └── demo_tp5.webm
└── UnityProject/
    ├── Assets/
    ├── Packages/
    ├── ProjectSettings/
    └── Tools/
```

## Demonstration

🎥 [Watch TP5 Demonstration](Screenshots/demo_tp5.webm)

## Documentation

[TP5 Technical Report (PDF)](Documentation/Rapport_TP5_Yahya_Elkhoulati.pdf)
