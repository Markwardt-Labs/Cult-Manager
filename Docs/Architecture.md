# Architecture

## Rules apart from scenes

Rules are plain classes with no nodes, so tests (including a bot that plays the whole campaign) run them directly. Views draw state and forward clicks.

## Town from a seed

Only the seed is saved for the town; `TownPlanner` lays out the same streets, buildings and props from it. The layout is hand-placed with seeded variety, which keeps wide roads and large buildings readable where a free generator would not. Sites are known to saves by their place in the layout's list, so its entries are moved, never reordered. Every business has a stall lot on the side its door faces (shops that front onto a shared block are moved so their lot sits before them rather than behind), with no stalls painted into the building's own art, so the lot you see is the real one; gas stations and the warehouse have a forecourt or truck yard, and tents have nothing. Every lot and industrial yard is let through the pavement to a road by a fixed gate, and nothing but cars stands on a lot's aisles and stalls. Every home but a tent has a driveway to the road (the trailer park has lanes of its own), found by a path search that goes round neighbouring buildings and joins drives already laid. A garaged home drives out from its garage door and keeps no car outside; other houses park one on most drives. Tests check that all paving meets a road, that every business has stalls near its door that meet one, and that every home has a drive. Where a car stands is decided by its home's own dice (from its position), so it never shifts the props set down elsewhere.

Buildings that come in several pictures have them dealt round, so a kind shows all it has before repeating. Every door but a tent's gets a path to a street's pavement, then open ground is furnished to suit what it belongs to; nothing bulky goes where it would block a way. Once all is set down, everything standing becomes solid, and so does any ground that can then no longer be reached: only what lies flat or low (flowers, grass, reeds, cardboard, candles) is stepped through. Smaller things turn solid last so that they do not change what the planner puts where. The thousands of plain props are drawn from one sheet packed at run time, since only things sharing a texture are batched.

Past the town's edge the same turf, streets and lamps run on into woods, further than the camera can see. None of it is part of the game: the camera's centre is held to the town on the grid, not to a box on screen, and the widest zoom is limited to what the country covers.

## Places are separate games

The valley and the city are each a `GameState` with its own people, map and reputation; the state in play holds the other in `Elsewhere`, so a save is one document nesting both, and `Switch` swaps them, rebuilds the town and restarts the day. Maps are rebuilt from the seed and cached per place. What spans places (the war in the city, outposts, raids on the valley) lives in `ConquestState`, which moves to whichever state is in play. Anyone who travels is copied into a twin in the destination and keeps the link, so they come back as the same follower with what they learned. Rules that mention reputation read the active place's ladder through `GameState.Level` and `Points`; what unlocks (capabilities, homes) keeps reading the valley's level. Views follow the place in play: the hud saves and reloads the game scene on arrival.

## Preferences apart from the game

Loudness and full screen belong to whoever is at the machine, not to a cult, so they live in their own file and survive a new game. Failing to write them is ignored.

## News that points somewhere

A piece of news may carry who it is about or where it happened, so its line on screen can lead there without reading names back out of the words.

## Revealed by reputation

Each reputation level lists the features it reveals, and `IUnlocks` answers whether one is in view. The interface asks it instead of comparing level numbers, so the order of the tutorial lives in the level list alone.

## Earning reputation

Rules that finish a major task report it to `IReputation` as a `Deed`, without knowing whether it counts; the level list alone says which deeds do and for how much, and may list one at several levels, so moving one between levels touches nothing else. Hourly work is never a deed. Rising is left to `IProgression` on the next tick, which keeps `IReputation` free of dependencies that the rules reporting to it also use.

## Pixel world, sharp interface

The world is drawn into its own viewport at an integer zoom with nearest filtering, while the interface is drawn at window resolution. Scaling one canvas for both would blur one or the other.

That viewport has the window's resolution though every coordinate in it is in pixels of the art, so the camera and whatever moves can sit between those pixels. They are all placed on one grid of screen pixels by `ITracking`, with the engine's own snapping off; what stands still must be placed on whole pixels of the art. Following somebody matches their movement outright and eases only the distance still to make up, after they have been moved on that frame. Trailing behind them, or snapping the camera apart from them, makes them shake against the ground.

## Light after dark

Night is one tint over the whole world. Lit windows, signals, street lamps and headlights are divided by that tint so they shine through it; lamps and headlights are additive pools on the ground, which buildings and people stand over. Which buildings have their lights on is a rule (`IBuildingLights`): a place of business while its doors are open, a home (or the cult's own house) while somebody awake is in it. Each building has its own set of window materials, so one that is dark stays dark all night, and lights fade on and off over a moment. Indoors the tint follows the hour as daylight at the windows, and gives way to lamplight only where the lights are on, so a home of sleepers is bluish and dim. A nightclub that is open also throws coloured lights, one wheeling over each piece of dance floor, added over the floor and tinted back through the indoor tint. Rain and fog are drawn on a layer of their own above the world, so they stay put as the camera moves.

## Isometric sorting

Tiles are 32x16 diamonds. Wide sprites are cut into tile-wide vertical strips, each sorted by its own depth, so people pass correctly in front of and behind large buildings. Highlights on the ground are cut and sorted the same way, so their far side is hidden by what stands on them and their near side stays in view. A prop of more than one cell sorts by its own front edge, which would draw one standing behind a building's back wall but reaching out past a corner over its roof, so wherever such a prop lies wholly behind or wholly in front of a building its strips are kept on that side of the building's own strips.

## Water

The town marks water cell by cell, which walking and planning go by, but tiles of it showed the grid. `IShoreline` smooths those cells into one irregular edge, and a pond is painted over the ground as a single picture with an earth bank, in the art's colors; the town map follows the same edge. The edge keeps inside the water cells, so nobody on dry ground stands in it. It rounds water a few cells across; a channel narrower than that would not show.

## Generated assets

Art and sound come from C# scripts in `Scripts/`, so style and sizes change in one place and nothing needs external licences. It also lets the art mark what the player may recolor.

## Look of the interface

The interface reads as the cult's own grimoire and altar rather than plain boxes: gilt frames with stones at the corners over mottled velvet, a hem of pennants under the top bar, pointed arches for the panel buttons, and on screens that stop the game the cult's symbol in a medallion, with candles beside popups and the main menu. It is pixel art from the same generator as the rest, drawn at half size and doubled, on one sheet that the livery recolors, so a change of colors needs no rebuilding. Compact buttons have art of their own with a one pixel rim, since a heavier one would swallow their words. Ornaments (`Flourish`, `Candle`, `Crest`) take their pictures from the theme, so a screen adds one without being handed any assets.

## Icons in text

Resources are written as pictures rather than words, in labels, buttons, tooltips, popups and news alike, so the icons are a font: each is a private use character that the theme falls back to, and the rules put it straight into their strings. It is a color font written by the art generator from the same grids as the icon sheet, because the engine tints any other kind of glyph, a bitmap font's included, with the color of the text around it.

## One autoload

`GameServices` builds the container, registers every asset and drives the simulation. Assets are loaded once at boot into the shelf, so drawing code never awaits.
