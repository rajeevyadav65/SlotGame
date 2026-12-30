# Slot Machine

A three-reel, single-payline slot game in Unity (6000.0 LTS, uGUI).

## Game overview

Start with 500 credits, bet 10, 50 or 100, and pull the lever (or press **Space**).
Press again while the reels turn to stop them quickly. You win when all three symbols match.

| Match   | Pays      | Chance per spin |
|---------|-----------|-----------------|
| 7 7 7   | bet x 100 | 0.24%           |
| BAR x 3 | bet x 30 + 5 free spins | 0.80% |
| Bell x 3   | bet x 13 | 1.90%         |
| Cherry x 3 | bet x 3  | 6.40%         |

Return to player is about 95%. When credits run out you can restart.

## Web demo

`demo/index.html` is a plain HTML5 version of the same rules and art, for trying the game online.
It is **not** the Unity WebGL build. Run it with `sh build-site.sh && python3 -m http.server --directory public`.

## Build and run the WebGL version

No build is committed yet; make it once:

1. Open the project in Unity Hub (Unity 6000.0 LTS with **Web Build Support**).
2. Menu **Slot Game > Build WebGL**. This generates `Reel.prefab`, the scene and `Build/WebGL/`.
   (**Slot Game > Build Scene** alone is enough to play in the Editor.)
   If the Console reports an input error, set **Project Settings > Player > Active Input Handling**
   to **Both**.
3. Serve the folder, because browsers will not run it from a file:
   `python3 -m http.server 8000 --directory Build/WebGL`, then open http://localhost:8000.
4. Commit the generated `.meta` files, prefab, scene and `Build/WebGL`.

### Or build on GitHub (no local Unity)

1. Get a free Personal license in Unity Hub on any computer (**Preferences > Licenses > Add**).
2. In the repo, **Settings > Secrets and variables > Actions**, add `UNITY_LICENSE` (contents of the
   `.ulf` file), `UNITY_EMAIL` and `UNITY_PASSWORD`.
3. **Actions > Build WebGL > Run workflow**. It commits `Build/WebGL` to `main`.

## Bonus features

- Free spins on triple BAR (bet locked at the winning stake)
- Quick stop, motion blur, curved-glass reel shading, chasing marquee lamps, coin shower, sound

## Approach

- **Rules are separate from Unity.** `Scripts/Core` holds money, payouts, RNG and the reel curve.
  The result is decided before the reels move; animation only shows it.
- **RNG:** `System.Random` seeded from a GUID, with per-reel symbol weights. It suits a demo;
  real-money play would need a certified, server-side RNG.
- **Scene as code:** `Editor/SlotProjectBuilder.cs` creates the prefab and scene, so layout changes are reviewable.
- **Art:** the supplied UI art is used for panels, popup and buttons. The machine, symbols, lever
  and background are higher-resolution redraws on the same geometry (`Tools/make_art.py`, which also makes the sounds).
  Set `UseHdArt = false` in the builder to use the supplied machine, symbols, lever and background.

## Layout

    Assets/Scripts     game code (Core = engine-independent)
    Assets/Editor      scene and WebGL builder
    Assets/Prefabs     generated reel prefab
    Assets/Animations  empty: all animation is code-driven (ReelMotion, Reel, WinEffects)
    Assets/UI          supplied art; UI/HD = redrawn art
    Assets/Sounds      generated effects

## Tests

    dotnet run --project Tests
