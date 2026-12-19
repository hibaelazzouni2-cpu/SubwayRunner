# Subway Runner

Subway Runner is a 3D endless runner built with Unity and C#. Switch lanes, jump, and roll to dodge obstacles on the railway. Collect coins, keys, and mystery boxes along the way, and look for power-ups like magnets, jump boots, and score multipliers.

## Run the game in Unity

1. Install Unity Editor **6000.6.10f1** through Unity Hub.
2. In Unity Hub, add the project folder containing `Assets`, `Packages`, and `ProjectSettings`.
3. Open the project and wait for Unity to import the assets and resolve packages.
4. In the Project window, open [SubwayRunner.unity](Assets/Scenes/SubwayRunner.unity).
5. Press **Play** in the editor toolbar and click the Game view to give it keyboard focus.

## Keyboard controls

| Action | Key |
| --- | --- |
| Move one lane left | A or Left Arrow |
| Move one lane right | D or Right Arrow |
| Jump | Space |
| Roll | S or Down Arrow |
| Use a hoverboard | H |

## Where to find the code

- [RunnerInput.cs](Assets/Scripts/Player/RunnerInput.cs) defines the keyboard bindings using Unity's Input System.
- [Player scripts](Assets/Scripts/Player/) handle movement, the camera, scoring, power-ups, and menus.
- [Track scripts](Assets/Scripts/Track/) generate and reuse track sections, adjust difficulty, and manage pickups.
