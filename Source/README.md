# BTD6 Helper 0.9.5 · Windows x64

**Use Simulation for the first run.** The desktop editor and simulator are usable offline. The calibrated game adapter is experimental. The screen reader has been checked on four real desktop screenshots and synthetic frames. The input adapter was exercised with a fake pointer. This release has not been tested with a live game. External automation may violate Ninja Kiwi’s rules. Only enable it where you have permission.

## Install and launch

1. Extract the entire folder first. Keep **BTD6 Helper.exe** together with the DLL and both JSON files. Run it as a normal user. The build targets 64-bit Windows with the **Microsoft .NET 10 Desktop Runtime x64**. This runtime was already present on the development machine. The executable is framework-dependent and unsigned. There is no installer, service, scheduled task or auto-start.
2. Double-click the executable. No online account or connection is used. If Windows reports that the desktop framework is missing, the executable needs that runtime before it can run. No runtime is bundled.
3. Leave **Source** set to **Simulation**. Select **Player → Start** and confirm the map. The first-run strategy contains five sample actions. The money, round clock, and events are synthetic. Starting in Simulation issues no operating-system mouse or keyboard events.
4. Press **F8** to stop everything. F9 toggles the overlay or restores its interaction. F7 captures a manual intent while recording. Change these in **Settings → Game & Controls**. A conflict blocks live control. Ctrl+S saves the strategy and Ctrl+Tab changes pages.

The app opens with command execution and all Assist features off every time. Simulation and Calibrated game are a shared source across Player, Recorder, Assist and the overlay. End active sessions before changing it.

## Editor

- Use **New**, **Save**, the **…** menu for rename, duplicate and deletion, and **Import** or **Export** for a version 1 JSON strategy. Selecting a name opens it. The Player toolbar uses the same collection.
- Select the map manually. You can enter any name. **Open map screenshot** expects a PNG cropped to the exact playable rectangle. Calibration can also crop it from a full-client screenshot. Without a screenshot the map pane stays empty. Choose **Change image** to replace a loaded screenshot. Replacing an image preserves normalized positions. Verify markers after any map, size or layout change.
- Select a row and change its properties below the grid. Use the right toolbar or Insert, Delete and double-click. For placement, choose an item, give it a unique target ID, then click the image or enter X and Y. These values are shown in image pixels and stored as fractions. The wheel zooms near the pointer. Fit resets zoom.
- A placement defines a monkey instance. Use the same target for its later upgrades, targeting changes or sale. Use one **Top**, **Middle** or **Bottom** upgrade per line. Basic crosspath checks apply. The editor does not know game-specific exceptions. The other supported actions are ability activation, hero placement and speed change. Type item names into editable lists as needed.
- **Money ≥**, **Round ≥** and **After action** are optional. A linked action must appear earlier. **Preview price** is a simulation value. The refresh button attempts a calibrated game read after a three-second delay. Live purchases require a freshly recognized price, regardless of preview price.
- **More options** sets priority, group, prerequisite and per-action input. Sequential follows row order. Flexible chooses the highest-priority eligible row, keeping table order for ties and respecting earlier actions on each tower. Mixed also requires the earliest unfinished numbered group to finish first. Groups must be nondecreasing. A cash reserve applies only to purchases.
- Save after editing. A screenshot travels inside exported JSON. Calibration and game keys stay on this computer. Review imported plans before running them. No scripts are loaded from strategies.

## Recorder

Choose a map, strategy and source. Manual mode registers one global shortcut during recording. Set the intended action, item and target, press **Record**, then use the shortcut at the placement location. **Add intent** adds a manual draft. In Simulation the position comes from the selected editor row. A live manual hotkey samples the game pointer and attempts a round read. These entries always need review.

Automatic Simulation replays a five-event fixture. The experimental live recorder compares calibrated controls and resulting visual states from the selected reference strategy. It can identify known transitions and flag unexplained spending. It cannot infer arbitrary new actions or reconstruct every change between frames. A placement position is estimated from the pointer at observation time. Rapid changes, purchases offset by income, and unseen non-purchase actions can be missed.

Pause, stop, move or delete rows. **Review in Editor** creates an unsaved draft. Inspect each flagged action, correct item, target, position, conditions and preview price, and clear **Needs manual review** under **Review action**. Save the result. **Save as…** accepts reviewed, valid actions only. The recording buffer is temporary. **New recording** clears it.

## Player, Assist and overlay

Player runs a snapshot of the selected strategy. Start with a fresh game and verify the selected map. There is no saved-game recovery. Purchases are considered every scan, including during active rounds. Game auto-start relies on the game’s own setting. Helper starts rounds requires a calibrated between-round state and start button. Simulation uses a synthetic round clock for both modes.

The player pauses after uncertain readings or failed verification. Inspect the activity log and the game. If the outcome is uncertain, Start and Resume are locked. Stop and begin a fresh game after inspecting the result. Completion requires a change into the configured visual result. There is no automatic retry or skip. When a failure affects shared state the helper stops all assistance too. Enable affected features again after checking the game.

Assist does not require an active strategy. Set preferences before enabling any feature.

- **Auto Collect Bananas** searches the play area for enabled banana and crate references, hovers over a match and checks its disappearance. It does not select farms. Moving or partially covered drops can be missed.
- **Auto Activate Abilities** supports one named ability at a time. Choose a first round and a repeat interval. Zero means whenever ready.
- **Auto Activate Powers** starts disabled. Set the owned power, earliest round and session limit. Confirmation defaults on. Enabling requires a separate prompt. A live activation requires a dedicated single-key binding, a positive recognized stock count, a matching ready state, a new result and a count decrease of one. No store, purchase or restock action exists. The helper reserves a use before sending a command, so a failed attempt may consume the allowance. Mouse-only power consumption and powers requiring extra placement steps are unsupported. Leave this feature off if the game has no suitable direct activation key. **End session**, F8 and closing the app clear the session limits and disable all features.
- **Settings → Appearance** controls size, opacity, position, lock, click-through and theme. Minimal and Compact are the only sizes. Drag the unlocked header. F9 restores interaction. Keep the overlay outside all recognition areas. The app requests capture exclusion, which depends on Windows and the display mode.

## Guided setup

Start in Settings → Game & Controls → Set up automatically. Connect a window or load a full-client PNG, check the numbers and play area, review missing evidence, then save. The next automatic setup points to the next missing reference. Offline checks do not enable live input. Retest after changing the window or profile. Copy your local data before saving a legacy profile in the updated format. See the package README for rollback.

When Helper starts rounds is selected, Continue rounds after strategy is optional and requires end-state references. A completed strategy does not establish a victory.

## Reading the supplied game layout

Open **Settings → Game & Controls → Advanced diagnostics → Read screenshot** and choose a PNG. This works offline, including in Simulation. Keep the whole board, wooden horizontal edges and right shop visible. The read-only check accepts a title bar or desktop margins. There is no need to teach digits first. The dialog displays cash, round, panel side, visible shop prices, and the three upgrade prices and separate sell value when available.

- Match each row to the strip of shop artwork shown beside the numbers. The reader does not determine item names, ownership or ability readiness. A partial row can have a readable price. A row with no detected price on either side is omitted. Do not assume the same item remains in the same slot after scrolling.
- If the selected Editor action is a purchase, select the price yourself and click **Set preview price**. This changes only the simulation price in the draft. The sale amount is excluded. Save from Editor if desired.
- With the upgrade panel closed, **Use play area as map** copies only the detected playing area to the strategy. It excludes the title bar, desktop, and shop. The on-map counters and existing monkeys remain visible. Use a fresh, empty scene for a new strategy. Confirm the map manually and check all marker positions.
- **Test screen reading** uses two screen captures when a game window is selected. With no saved regions, or with tracking enabled, both captures must have matching numbers, prices and panel position. Manual profiles retain their original test. No action is sent.
- **Track detected regions except corrected numbers** is opt-in in the calibration dialog. Use Capture in 3 s or a full game-client PNG without desktop margins. Enabling it sets the play area and lets the built-in digit library read the supported cash and round display without teaching digits. Calibrate each Price rectangle centered on its visible amount. The reader looks up the matching slot at execution time and rejects a wrong-side upgrade price. Recalibrate any control that moves. The state, Button, Selected and Result references are still required. Round limit and power stock still require the manual digit method. Automatic tracking does not identify game state or enable game input.

The built-in examples cover a single layout with a 1,680-pixel-wide game area, a standalone round 1, white prices and a seven-digit balance. The reader depends on matching borders, button colors and positions. Different game layouts, short balances that shift the currency symbol, round fractions, colored prices and other display scales remain unverified. Use manual calibration for unsupported screens. A screenshot read is diagnostic only.

## Advanced manual calibration

Use **Settings → Game & Controls → Advanced diagnostics → Load screenshot** first. A calibration screenshot must be an unobstructed PNG of the full game client, excluding the Windows border and title bar. Use the same aspect ratio and game interface layout for every example. The game window list looks for **BloonsTD6.exe**. Capture and Test screen reading give three seconds to focus the selected game. These operations read the screen only.

1. Select a region role, drag a rectangle, and click **Set region**. **Save profile** commits all current mappings. Reopen another screenshot to add regions from a different state. One local profile is maintained. Back it up before replacing it.
2. Draw **Play area** around the playable map without the sidebar. Optionally use **Use play area as map** and save the current strategy in Editor.
3. Define **Money**, **Round** and optionally **Round limit** separately. Draw tight boxes tall enough for the full digits and wide enough for changing values. Keep currency icons, slashes, labels and unrelated bright shapes out. Enter the digits shown, excluding punctuation, then set the region. Teach all digits 0–9 using several images. A repeated role keeps previous labeled glyphs but replaces its rectangle. The reader uses bright digit silhouettes. Touching digits, colored text, backgrounds, animation and zoom can break segmentation. Use Test region on a different screenshot before relying on any reading.
4. For **Playing** and **Between rounds**, capture different distinctive states of a stable game control. Never use a shared or mostly empty patch. Exactly one must match. Teach Victory and Defeat from examples if available. A **Round button** reference is needed for application-controlled round starts.
5. For each strategy row teach **Button** on the actual actionable control. Its center is the mouse target. For keyboard use, supply a single letter or digit matching your game configuration. Teach **Result** on a distinctive area showing success which differs from the pre-action state. Use **Price** for the matching displayed price. Teach **Selected** for a placement preview or a unique selected tower state for upgrade, sale and targeting. Prepare separate shots as needed. Editing the map, item, target or coordinates invalidates the corresponding live binding.
6. For Assist, first set the names in Assist. Add matching Button and Result references for the named ability or power, Count for owned powers, and tight Banana and Crate references for the desired drops. Test regions on separate positive and negative examples. A match against the training image alone is insufficient evidence.
7. Save the profile. Select the game window again after restarting. Test screen readings before attempting any authorized interaction. The calibrated source gives a second warning before input. Return focus to the game within four seconds. Missing or conflicting readings halt execution. Stop with F8 if anything looks wrong.

### Limits of this build

Four real screenshots have been checked. No live game tests were run for this version. Automated purchases, consumables, fullscreen behavior and multi-monitor scaling remain unverified. The built-in digit data contains numeric glyph features derived from the supplied images. No original desktop PNGs are included in the code or executable. A separate local profile is required for live actions. Rapid income can make two readings disagree. The adapter requires relevant controls to be visible, does not scroll the shop or resolve arbitrary dialogs, and handles single-step actions only. Some upgrades, targeting cycles, hero selection, powers, ability targeting and nonstandard layouts may be unavailable. A visual template cannot guarantee object identity or distinguish every unexpected screen. Avoid unattended use.

The adapter uses Windows foreground client-area screen capture, normal visible pointer motion and standard Windows input. It checks focus, geometry and pointer position during transactions. It cannot detect every user action between transactions. Prefer windowed or borderless mode. Exclusive fullscreen, capture-blocked content, obscured windows, elevated games and incompatible overlays may fail. The window must remain unobstructed. No memory reading, injection into the game, game-file changes, network service or detection-evasion mechanism is used.

See Docs/PERFORMANCE_REPORT.md for offline timings. The active reader captures full client frames, shares a pair between features, and analyzes calibrated regions. Collectible search scans the play area. Large resolutions can raise memory and processor use. Increase the read interval to reduce sampling. Idle playback and recording do not poll.

## Data, build and verification

Settings, the library, calibration and rolling activity logs are under `%LOCALAPPDATA%\BTD6 Helper`. Close the app before backing up that folder. Exported images and calibration contain local visual data. Avoid capturing unrelated information. Uninstall by removing the executable. Preserve the local data folder if you want to keep your strategies.

The source uses WPF, C# and the .NET 10 Windows Desktop SDK, plus Windows APIs. No third-party runtime libraries are bundled. Windows and .NET remain subject to their respective licenses. The full archive includes user-supplied desktop screenshots for offline tests.

Keep Source and Tests together. From the extracted source folder on Windows with the x64 .NET 10 SDK installed, run these PowerShell commands.

```powershell
.\test.ps1
.\publish.ps1
```

The first command builds and tests. The second produces `bin\package\BTD6 Helper.exe` and runs its embedded test harness in isolated test mode. The test mode opens a transparent offscreen window, avoids system hotkeys, uses fake input devices, and writes test results and rendered views under `bin\verification`. This build uses the locally available desktop targeting pack and publishes the executable with adjacent runtime files. Copy the whole package folder.

See the accompanying test report for individual assertions. The regular test harness covers simulated fixtures and local UI rendering. The separate screenshot checks take the four original PNGs in submission order as 1.png through 4.png. Use a dedicated writable test folder because the harness writes rendered previews beside the fixtures. Run the packaged executable with arguments `--check-frames "<fixture folder>" "<full report path>"` and wait for its exit code. The `--learn-fixtures "<fixture folder>"` developer option generates digits.json and training.log there from screenshots 1 and 4 only. Screenshots 2 and 3 were held out of the digit examples. These checks do not estimate general recognition accuracy. For a live validation pass, supply separate full-client screenshots at two resolutions showing the normal money and round display, between-round control, shop, hero, upgrade panel before and after, ability ready and cooldown, banana and crate, and optional power inventory. Explicit authorization is still required before any development test sends game input.






