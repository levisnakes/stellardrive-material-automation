# Speed

Measured by the test program on the developer's computer, outside the game. **These are simulated.** They cover the mod's own rules, not Unity, drawing, or the network. Nobody has measured the mod in the game with this many machines yet.

The game has 20 ms for each of its steps on the host.

| Machines | Rules for all of them, each step | Following a line through all of them | One page of the terminal's list |
|---|---|---|---|
| 10 | 0.002 ms | 0.004 ms | 0.002 ms, 871 bytes |
| 50 | 0.010 ms | 0.010 ms | 0.007 ms, 3,451 bytes |
| 100 | 0.024 ms | 0.019 ms | 0.005 ms, 3,451 bytes |
| 250 | 0.094 ms | 0.047 ms | 0.005 ms, 3,451 bytes |

What keeps it small: machines plan twice a second instead of every step, the terminal looks at the network every 2 seconds and sends at most 40 machines at a time, history is 180 points for each material and never grows, and status lights are only sent when they change.
