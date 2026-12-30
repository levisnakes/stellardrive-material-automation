# Playtest checklist for 0.9.0

None of this has been done in the game yet. Tick a box only when you have seen it happen.

**Before you start:** copy your save folder somewhere safe and use a **new world**, not your main one. Everyone needs the same version. Remove any older `MaterialAutomation.dll` from `Mods`.

If something goes wrong, write down the step number, what the machine's status line said, and keep `MelonLoader/Latest.log`.

## Alone, from a new world to hydrogen

### 1. Start
- [ ] 1.1 The game starts, and the log has no red lines about Material Automation.
- [ ] 1.2 The build menu has the tabs Automation, Factory and Fluids. No Extra tab.
- [ ] 1.3 The research screen shows all new boxes, and you can read the text in them.
- [ ] 1.4 Ship Saw > chest > Wood Thruster: the saw fills the chest and keeps the thruster running.

### 2. Steel
- [ ] 2.1 Research Item Pipes, Charcoal and Steelmaking.
- [ ] 2.2 Kiln and Smelter on one line with a chest make steel with nobody touching them.
- [ ] 2.3 Each has a small light: green while working, yellow while waiting, white when done.
- [ ] 2.4 Open the Smelter while it waits. It says how much of what is missing.

### 3. Components
- [ ] 3.1 Research Mechanical Manufacturing. Build a Mechanical Press, a Wire Mill and three Assemblers.
- [ ] 3.2 Set the Assemblers to components, motors and frames. All three run from one shared line of chests.
- [ ] 3.3 The press moves, the spool turns, and the Assembler's arms move. All stop when the machine stops.
- [ ] 3.4 Take the power cable off. The light turns blue and the menu says how many watts are missing.
- [ ] 3.5 Each machine stops at its own target.

### 4. Power and storage
- [ ] 4.1 The Industrial Generator runs on charcoal. Its menu shows what it gives and how long the fuel lasts.
- [ ] 4.2 With nothing using power, it burns no fuel.
- [ ] 4.3 Fill a silo past 200 of one material. "Take a stack", "Take all" and "Put in" work, and no items disappear.
- [ ] 4.4 Try to take down a silo that is not empty. It stays, and a message tells you why.
- [ ] 4.5 The Priority Splitter follows each of its three rules.

### 5. Fluids
- [ ] 5.1 The Industrial Ethanol Distiller fills an Industrial Fluid Tank past what a small tank holds.
- [ ] 5.2 The Industrial Gas Intake collects oxygen outdoors, and says why not when it is indoors or in space.
- [ ] 5.3 You can open the tank. It shows the amount and which way it is changing. Its gauge and light match.
- [ ] 5.4 The Fluid Stock Monitor turns a distiller on and off by itself.
- [ ] 5.5 The Fluid Valve opens and closes by signal. Both sides level out through an open valve, slowly and without flickering.
- [ ] 5.6 The Flow Meter shows a sensible number and the right direction.

### 6. Industrial Chemical Thruster
- [ ] 6.1 Both fuels work in either socket. It clearly pushes harder than the game's own.
- [ ] 6.2 A signal between 0 and 1 changes its thrust.
- [ ] 6.3 The flame comes out of the nozzle, not from inside or beside it.
- [ ] 6.4 The game's own chemical thruster on the same ship still works.

### 7. Electronics and the terminal
- [ ] 7.1 Circuit boards, Reinforced Glass, Lightweight Alloy, Processing Units and Advanced Industrial Frames can all be made.
- [ ] 7.2 Look at the Factory Control Terminal and press the normal interact key. The window opens, the mouse is free, and the ship and camera do not move.
- [ ] 7.3 Esc and Close both close it, and you can walk again right away.
- [ ] 7.4 Overview: the number of machines is right, also with pipes in a loop.
- [ ] 7.5 Empty a chest that a machine needs. A warning appears within a few seconds. Inspect opens that machine.
- [ ] 7.6 Materials: search and sorting work. Set a "Warn below" number and see the warning.
- [ ] 7.7 Fluids: the bars match the tanks.
- [ ] 7.8 Machines: every filter works. Open a machine and change its recipe from there.
- [ ] 7.9 Statistics: the lines follow what really happened. Nothing is drawn for things you never made.
- [ ] 7.10 A second factory that is not connected does not show up.

### 8. Hydrogen
- [ ] 8.1 You can reach Otrera d with chemical thrusters.
- [ ] 8.2 The Laser Turret mines ice, and the ice reaches the chest.
- [ ] 8.3 The Electrolyzer fills one tank with hydrogen and another with oxygen, twice as much hydrogen.
- [ ] 8.4 Let the oxygen tank fill up. The machine pauses and says so. Set oxygen to "Throw it away" and it goes on.
- [ ] 8.5 The Hydrogen Thruster runs with a blue-white flame. One Electrolyzer keeps it at full thrust.
- [ ] 8.6 The Industrial Electrolyzer feeds four Hydrogen Thrusters.

### 9. Fluid Dock
- [ ] 9.1 Two ships, docking doors locked, a Fluid Dock on each. One set to Sends and one to Receives on the same line: fluid moves.
- [ ] 9.2 It stops at once when you undock.
- [ ] 9.3 Keep back, Fill up to and the allowed fluids all work.
- [ ] 9.4 With one of them on Closed, nothing moves.

### 10. Saving
- [ ] 10.1 Write down the amounts in a silo, two tanks, a running Assembler and a generator. Save, quit, load. All are the same.
- [ ] 10.2 Machine settings, warnings and valves are as you left them.
- [ ] 10.3 Load a **copy** of a world from 0.8.1. The old machines, items and settings are still there.

## With a friend

Both on 0.9.0. Do these as the player who **joined**, unless it says otherwise.

- [ ] M1 Someone with 0.8.1 joins: the new parts are locked for them and nothing breaks.
- [ ] M2 You see lights, arms, fans and gauges move the same as the host does.
- [ ] M3 Open machine menus before the host has opened any. The numbers are filled in.
- [ ] M4 Change a recipe. The host sees the change, and the machine follows it.
- [ ] M5 Open the terminal, a tank and a thruster. All show the host's numbers.
- [ ] M6 Change a machine's settings through the terminal.
- [ ] M7 "Take all" from a silo gives the items to you, not to the host, and none twice.
- [ ] M8 Both of you take from the same silo at the same moment. The total stays right.
- [ ] M9 Leave and come back. Everything still shows and works.
- [ ] M10 The host restarts the world. Amounts and settings are the same.
- [ ] M11 The host destroys a machine while you have its window open. The window closes.
- [ ] M12 Fly fast with a joined player on board while a large factory runs. Look for stutter.

## Big factory
- [ ] B1 50 machines on one network: note the frame rate with and without the terminal open.
- [ ] B2 100 machines or more: the same.
