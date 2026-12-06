# World and city

`Atlas`, `Travel`, `Conquest`, `CityPlanner` and the city climb: the map of places, journeys between them and the war for the city.

## Places and journeys

`Atlas` lists the destinations: the valley, the city, three outposts and the home towns of three rival cults (shown on the map once found). The valley and the city each have a `GameState` of their own, one in play and the other kept in `Elsewhere`, standing still. The cult's resources and reputation are copied across at every change, from the one in play.

The world map (`WorldMap`) is a full-screen overlay over the game: a generated terrain picture (`Scripts/GenerateWorldArt.cs`) with one large landmark sprite per place, roads drawn from the valley (and from the city to rival towns) and little else on screen. Clicking the valley or the city looks at it (`Travel.View`) and closes the map; a small button beside either goes there. Outposts and rival towns have no map of their own, so a click opens a compact card to claim or storm them. The map follows the learning curve: each place has a `Reveal` level, and only places at or below the current level are drawn (rival towns also wait for their home to be found), so the first map is the valley, the city and the road between them, lying in fog that thins round every known place and road. The level-up notice names the places a level adds.

`Travel` keeps looking at a place and going to it apart. `View` makes the other place the one in play and moves nobody. `Go` takes the prophet, and the Acolytes and High Priests called to his side (capped by what the other end can hold), spends the road's hours and makes the place the one in play if it is not. The prophet is in one place at a time: where he is not, his record is `Away` and `Gone`, so nothing there sees or drives him, and war actions there are refused until he comes. The city is founded on the first look or visit, and the road opens at the level after the valley's last.

The cult has one home, the valley's. The city's `SanctumLevel` stays 0 (no roof, as on the first level), so nothing there is a home, and rooms and moving house are refused. What the valley's home holds is carried as `Housing`, the room the faithful have in the city.

## The city map

`CityPlanner` plans a 9 by 9 grid of wide streets: boulevards with three lanes each way and cross streets with two, both with broad sidewalks, against the town's two and one. The inner six by six blocks are the playable districts, each with required and filler buildings and one seat (its heart, where fights are staged). The outer ring is built the same way but kept as `Backdrop`s, walled off, never entered or picked. Districts are planned in an order that leaves the starting district the first of each kind, so the cult's starting buildings are the first of their kind.

Every block is packed corner to corner: two rows of towers with a four cell service alley between them, filled from the district's required list first and its fillers after, each choice leaving either almost no gap or room for another tower. The city does not have more businesses than the town, it has larger ones: `SiteCatalog.Metropolis` holds a tall version of each kind (the general hospital where the town has a clinic, a department store for the supermarket, the cathedral, the university, hotel towers and penthouse towers for motels and manors) with its own picture under `Assets/Buildings/City`, a footprint far bigger than the town's, a `Storeys` count for the inside and a `Staffing` multiple so that one large building does the work of several small ones. Small businesses may still repeat a few times but are capped, and apartment towers fill the rest. Houses and trailers do not exist in the city; tents camp in the alleys. The inside of a tower is the kind's own layout with offices above its hall (`BuildingLayouts.Raised`), or its upper floor repeated for homes, so a hospital has wards, a hotel has rooms and a tower has flats floor after floor.

The city is dirty. Props fill the alleys and pavements with bins, bags, heaps of rubbish, litter, newspaper boxes, vendors and street trees, and `GroundView` overlays rubbish, stains, cracks and soot from the grime sheet over pavement, road, concrete and plaza tiles.

`PopulationBuilder` fills the whole map: jobs at every site, heads for every site that has one, and more retirees and many more drifters, who have no beds and sleep out. When beds run short it doubles up rather than dropping people.

Every person on a map this size needs their own walks, so the city is the costly part of the simulation. The path search is made slightly hurried there, and the nearest place of a kind to a spot is remembered, which together cut a city day's time by more than half.

## The war

`Conquest` keeps the rules; `ConquestState` holds what must be saved. Actions are all refused outside the city. Fights are real skirmishes with a `SkirmishCause` and subject (a district, a rival), staged at the district's seat, a rival's town (a park) or the cathedral, and their outcome is read when the battle ends. A raid on the valley is a real fight if the prophet is home, and otherwise settles itself by the strength of those left there.

## Reputation

There is one ladder for the whole game, `ReputationCatalog.All`: the valley's twelve levels, the level where the town is taken, and the city's ten (`CityClimb`), numbered on from there. Taking the town is only the climb reaching its next level. `Reputation.Standing` says how far into the city's levels a level is, which is what the war is fought at. Looking into the city finds rivals from city level 3, their homes from level 5 and the order from level 9; `Reputation.Exhausted` counts each deed once there is nothing left to do of that kind. Only the last city level ends the game.
