# Echo Pads

Watch the pads light up, listen to the tones and repeat the sequence. Each successful round adds a step.

## Run

Open the project in Unity **6000.3.23f1** and load [EchoPads.unity](Assets/EchoPads/EchoPads.unity).

- **Desktop** — press Play and click the pads with the mouse.
- **Android** — install Android Build Support, select Android and use Build and Run on an ARCore device. Grant camera access, scan a flat surface and place the board when the preview fits.

## Code map

| Area | Entry points |
| --- | --- |
| Sequence and input checks | [SequenceGame](Assets/EchoPads/Rules/SequenceGame.cs) |
| Round flow | [EchoGame](Assets/EchoPads/Runtime/EchoGame.cs) |
| AR placement | [ArPlacementGuide](Assets/EchoPads/Runtime/ArPlacementGuide.cs) and [BoardFootprint](Assets/EchoPads/Rules/BoardFootprint.cs) |
| Visuals and tones | [PadBoard](Assets/EchoPads/Runtime/PadBoard.cs) and [PadAudio](Assets/EchoPads/Runtime/PadAudio.cs) |
| Interface | [GameHud](Assets/EchoPads/Runtime/GameHud.cs) and [Menu](Assets/EchoPads/Runtime/GameHud.Menu.cs) |
