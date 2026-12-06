# Interiors

Any building can be looked into. Open ground cannot, nor can the cult's own lot until a house stands on it.

## Only a view

Nothing indoors changes the game. The town already knows who is at which building; the interior places and walks them so that it can be seen. Positions inside are not saved.

Somebody is inside a building once they have arrived, and out of it as soon as they set off, patrol its door, work or answer the door outside it, or fight outside it. Prisoners are in the police station. The prophet is no exception: indoors they leave the town like anyone else, and a golden arrow over the building's door shows where they are.

## The viewpoint

One service holds which building and floor are looked into and who is followed, so the world and the interface agree and tests can drive it without a scene.

- Following somebody goes in and out of buildings, and up and down stairs, with them.
- Panning or changing floor by hand stops following without leaving the building.
- Leaving stops following, or the camera would be pulled straight back in.
- Looking at a place (map, news, a fight) returns to the town. A person clicked on the map is followed, indoors if that is where they are.
- Going home (the Home page, or news of the home with no fight at its door) opens the cult's own room, on its floor. A park bench has no inside, so it is looked at in the town.

## Loading

Laying out a building is the slow part of looking into it, so nothing waits for it on the frame it is asked for. The inside is laid out from a copy of what it depends on (who lives there, the cult's rung and rooms, the seed) and kept until that changes, so asking again is free. It is prepared on another thread ahead of need: the cult's home as soon as it or its rooms change, and a building as the pointer rests on it. Going home or double clicking a building not yet laid out dims the screen and goes in when it is ready, with the game running meanwhile.

The view puts a floor up a piece at a time (floor, furniture, partitions, lights) within a few milliseconds of each frame, and sorts what stands on it back to front on another thread, showing it once sorted. Later sorting, as people walk, is quick and done at once.

## Buildings, floors and rooms

A building is drawn inside to the scale of what it is, about a metre to a cell, not to the lot it takes up in the town: a block of flats is a long hallway with whole flats off it, a school has its classrooms, hall and library, a warehouse is mostly racking. A tent is too small to go into and has no inside at all. A building has as many floors as its picture shows, and shared floors differ where the real thing would (a lobby downstairs, a laundry and lounges above). The cult's own house grows with each rung, and each room fitted to it adds a room of its own in a wing along the east side of every floor (a plain lounge upstairs), which opens off whichever existing room it touches most and leaves every other room's place and number as it was.

A large floor would be too small to read if made to fit the window, so it opens no further out than the town is first seen. The wheel brings the whole floor into view, panning looks around, and the view goes along with whoever is followed. Where home does not fit, it opens on the cult's room.

Each floor is shared out exactly into rooms, with doorways between them and stairs in the same place on every floor. A doorway that is a single gap in a wall has a door hung in it, drawn in the view as a frame with a shut leaf, which swings open into the room in front only while somebody walks through the doorway (and, where walls are full, the wall carried on above it, cut from the wall sheet itself so it lines up pixel for pixel with the wall to either side); a room may be open along a whole side wall, but never along a wall at its back or front, which always has a wall with a door, so no back wall goes missing; the lockup keeps bars with open gaps. The lockup's walls are bars, with no way through. Each room is furnished and decorated, walls included, from what it is for and what building it is in, at whatever size it is. Furniture that would block a doorway or cut off a corner is not put there, so every place can always be walked to. Seating in lounges, halls, waiting rooms and foyers is scattered rather than gridded: groups of several arrangements are nudged off a loose grid, some left out, and no two neighbours are alike, chosen by a hash of the room's place so a rebuilt town looks the same. A cinema hall has one wide screen made of sections, seats across its whole width but for a hall down the middle and along both walls, and its seats are drawn in two layers (cushions, then backs) with whoever sits ordered between them. A warehouse has tall storage racks in runs with cross aisles, and restrooms have a row of stalls along the back wall. Pieces are drawn facing down and to the left, or mirrored to face down and to the right, never away from the viewer: mirroring suits the left-hand wall, but against a right-hand one it would point a front into the wall, so there a piece with a front is left as drawn, and only if it is one cell long.

The city's towers are laid out like their small kinds but taller: a tower of one floor gets offices over its hall with the stairs at the back of the hall, and a building of several floors repeats its upper floor, with the apartment and hotel layouts growing by floors of flats and rooms.

## No two homes alike

Each home is numbered among its kind, and each flat and motel unit within its building, counting from a point the town's seed picks. The number is spent digit by digit on the choices of plan (mirroring, order and size of rooms, how a flat or unit is divided), so no two share a plan; it also picks floors, walls, furniture and wall hangings. A tent is one room in a few sizes, so tents differ mainly in how their things lie. Nothing needs saving, since the same town always comes out the same. Other buildings are drawn alike for each kind, and so are the shared rooms of blocks and motels and the cult's own room.

Plans that vary must still hold every bed wherever doorways fall, so beds are tried everywhere before being given up, and the tests go through every plan of every home. Two rooms of a strip that can swap places need different widths, or swapping them changes nothing.

## What hides what

The walls between rooms stand at the height of the back walls by default, for the look of real rooms; marks over people still show through. The player can cut them low (a preference, not part of the save), so that nothing hides anyone. The two near edges stay open either way. Full walls are painted like the back ones, without windows.

Walls, furniture, people and candles are ordered by the floor each stands on, not by a single point: of two that overlap on screen, the one farther back along that part of the screen is drawn first. Sorting by one point goes wrong for anything long, as a wall beside the far end of a bed would be drawn over the bed. Somebody on a chair or a bed is drawn over it.

Some pieces move: fireplaces (with a warm glow that flickers over the room), candles, televisions, aquariums, jukeboxes, arcade machines, monitors, grandfather clocks, washers, stoves and fonts. Each is drawn whole in six frames on a second sheet by the art script, with a seventh showing it switched off, whose row order the game's `FurnitureKind.Animation` mirrors, and the view swaps frames by time with a per-piece offset, so no two stand in step. Flames, candles, screens and arcades take frames in no set order; the rest cycle. Appliances (fireplace, television, washer, stove, jukebox, arcade, monitor) show the off frame, and the fireplace its glow no longer, unless somebody awake, standing or sitting and not passing through, is within reach of them: a few cells for most, farther for a television or fireplace.

A large piece shows only what goes with it on the wall behind it, so a fridge never has shelves behind it nor a fireplace a poster; anything that does not go with it is left as plain wall.

The cult's banners hang on the back wall of its room, and of the main room of every business or office it holds (outside, such a place flies a banner on a pole and a candle either side of its door, put up and taken down as the hold is won and lost; in the city it does the same at the seat of every district the cult holds). Where that is a wall between rooms (a motel unit, a flat) they are ordered like anything else that stands, just before it, at either height, and never across a doorway.

## Whose room

Every motel guest has a unit and every flat tenant a whole flat to themselves, and each member of a household a place in a bed in a bedroom, or a bedroll on the floor when there is no bed, dealt in a fixed order. A couple shares a double bed. Anyone else gets a single bed while one is left, then a double to themselves, and shares one only when there is nothing else. A tenant has the run of all their rooms and nobody else's; they sleep only in their own bed. One motel unit and one flat are kept back, so that the prophet can move in without moving anyone: while that building is home it is the cult's room, dressed in the cult's colours. In the cult's own house it is the main hall.

Followers who had no bed there take a free one in a dormitory, and once those run out lay bedrolls in the dormitories, the cult's room and then the halls. Nobody else's bed is taken or moved for them.

## Places and walking

Rooms list spots to work, sit, sleep, browse, dance, stand in the ritual circle or be locked up, enough of them (queues and drinkers on their feet included) for a building at its busiest. Somebody takes a spot in their own room first, then in a room open to all; callers on an errand take the waiting room first, and most of those out where there is a dance floor take to it while the rest sit out; other people's rooms and beds are left alone. The cult's rites and gatherings crowd into the cult's room, guests and all, which is dressed for as long as they last. What somebody is doing picks the kind of spot; when none is free they stand somewhere they can walk to. Whoever is there when a building is opened is already settled. Later comers walk from the door, and goers walk out, through the doorways, around the furniture and by the stairs. Two who meet take seats together, at a table where one is free. Otherwise, and for rites, whoever has come to somebody goes to stand next to them and the two face each other; the other stays put, though a sleeper leaves their bed. Walking stops with time and is at most three times as fast, however fast time runs.

## Gestures

Once somebody is where they were going they are seen at something: whatever the town says they are doing, or else what follows from why they are there and what the spot is for. A spot can name its own gesture (typing at a desk, hammering at a bench, dancing on the floor) and whether one sits there. Beds are lain in, and two idle people seated side by side chat.
