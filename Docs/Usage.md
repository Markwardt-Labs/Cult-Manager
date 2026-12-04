# Usage

## Playing

Start with `dotnet run --file Scripts/Run.cs`.

| Input | Action |
| --- | --- |
| WASD / arrows, middle drag | Pan |
| Mouse wheel | Zoom |
| Left click | Inspect a person or building; pick a mission target |
| Right click | Walk the prophet there |
| C | Find the prophet |
| P, F, H, J, M, T, G | Prospects, followers, home, journal, missions, town, dark arts |
| Space, 1, 2, 3 | Pause, normal, 10 times as fast, 60 times as fast |
| Esc | Close, or the pause menu |

Panel and time keys work once their buttons have appeared.

## Your cult

New Game first asks for the cult's name, symbol and colors and the prophet's name, body, hair and skin, with a preview. Surprise me makes all of it up. To change any of it later, click the cult's name at the top left or use the pause menu; time stands still meanwhile.

## First steps

Follow the objectives at the top left. The buttons at the bottom left beg for money, find the nearest stranger and search the trash. A person's own page holds everything that can be done with them: talk, gifts and rites. A new panel button pulses gold until opened.

## Marks over heads

| Color | Meaning |
| --- | --- |
| Grey | Met |
| Green | Met, and open to the cult |
| Red | Ready for a rite |
| Purple | Follower |

A pennant in the cult's color marks where the cult lives.

## Saving

The game saves itself every two game hours, and from the pause menu. There is one save, in Godot's user folder; Continue on the main menu loads it. Saves carry a format version, and a save of another version is not loaded.
