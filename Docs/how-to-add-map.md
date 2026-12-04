# How to add the map (M2, wired up in M5)

The map is one script, `Assets/Dialogue/MapUI.cs`. It reads the `LocationRegistry` asset (M1) and draws one pin per philosopher on a top-down picture of the world. Pins are grey until the philosopher's `$met_` variable is true in Yarn, and a "you are here" arrow follows the player while the map is open.

## 1. The registry and the map image

1. Create the registry if it doesn't exist yet: **Assets > Create > MIHLab > Location Registry**, then fill it in (sample in the header comment of `LocationRegistry.cs`). Every philosopher needs a **Met Variable** (e.g. `$met_descartes`) that their dialogue sets to true, or their pin stays grey.
2. Make the map picture: in the scene, put a camera straight above the play area looking down (Rotation 90, 0, 0, Projection *Orthographic*), frame the whole area, and save a screenshot (or draw one). Import it as a **Sprite (2D and UI)**.
3. Write down the world X and Z of the picture's bottom-left and top-right corners (move an empty GameObject to each corner and read its Position). These go into **World Min** and **World Max**.

## 2. The UI

1. **GameObject > UI > Canvas**. For VR, set the Canvas **Render Mode** to *World Space* and parent it to the left hand or wrist anchor (scale about 0.001); on desktop/phone leave it *Screen Space - Overlay*.
2. Under the Canvas: **UI > Panel**, name it `MapPanel`.
3. Under `MapPanel`: **UI > Image**, name it `MapImage`, drag in the map sprite, tick **Preserve Aspect**. Leave its anchors and pivot at the centre.
4. Under `MapImage`, make the pin template: **UI > Button - TextMeshPro**, name it `PinTemplate`, size about 24 x 24. Give its child text a small font and move it just above the button. Untick it (MapUI copies it and hides the original).
5. Under `MapImage`, make the marker: **UI > Image**, name it `YouAreHere`, use an arrow sprite pointing up, size about 24 x 24.
6. Optional: under `MapImage`, **UI > Text - TextMeshPro** named `AreaLabelTemplate`, for area names. Untick it.
7. Optional, for phones: a **UI > Button - TextMeshPro** outside `MapPanel` labelled *Map*.

## 3. The script

1. Add **MapUI** to the Canvas (or any object that stays active; not to `MapPanel`, which gets switched off).
2. Fill in: **Registry**, **Map Panel** = `MapPanel`, **Map Image** = `MapImage`, **World Min / World Max** from step 1.3, **Pin Prefab** = `PinTemplate`, **Area Label Prefab** = `AreaLabelTemplate` (optional), **You Are Here** = `YouAreHere`, **Player** = the XR Origin's Main Camera (left blank it uses `Camera.main`), **Mobile Toggle Button** = the *Map* button (optional).
3. **Dialogue Runner** can stay blank; it is found automatically.

## 4. Opening it

- Keyboard: **M** (change **Toggle Key** if M is taken).
- Phone: the *Map* button.
- VR (hands): point a wrist-menu button's **On Click ()** at `MapUI > Toggle`. The script has no hand gesture of its own.
- From another script: `mapUI.Toggle()`, `Open()`, `Close()`.

## 5. Checking it in play mode

- Press M: the map appears, every philosopher has a grey pin showing "?".
- Talk to Socrates, open the map again: his pin is white and named.
- Walk around with the map open: the arrow moves and turns with you. If it moves the wrong way, World Min / World Max are swapped or wrong.
- Pins for walking philosophers use their live position if the registry's **Scene Object** names their GameObject; positions are re-read each time the map opens.

## For the notebook (M3)

Clicking a pin raises `MapUI.PinClicked` (C#, gives the registry entry) and `On Pin Clicked (String)` (Inspector, gives the philosopher id). The notebook panel listens to one of these.
