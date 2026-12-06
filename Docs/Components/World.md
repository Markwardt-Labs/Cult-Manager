# World and city

`Atlas`, `Travel`, `Conquest`, `CityPlanner` and the city climb: the map of places, journeys between them and the war for the city.

## Places and journeys

`Atlas` lists the destinations: the valley, the city, three outposts and the home towns of three rival cults (shown on the map once found). `Travel` opens when the valley is taken, picks the party from followers called to the prophet's side (capped by what the other end can hold), spends the road's hours, and founds the city on the first visit. The city starts on a one-room shack lot, so the first levels are a real foothold.

## The city map

`CityPlanner` plans an 11 by 11 street grid. The inner nine blocks are the playable districts, each with required and filler buildings and one seat (its heart, where fights are staged). The outer ring is built the same way but kept as `Backdrop`s, walled off, never entered or picked. Districts are planned in an order that leaves the starting district the first of each kind, so the cult's starting buildings are the first of their kind.

`PopulationBuilder` fills the whole map: jobs at every site, heads for every site that has one, and more retirees and drifters. When beds run short it doubles up rather than dropping people.

Every person on a map this size needs their own walks, so the city is the costly part of the simulation. The path search is made slightly hurried there, and the nearest place of a kind to a spot is remembered, which together cut a city day's time by more than half.

## The war

`Conquest` keeps the rules; `ConquestState` holds what must be saved. Actions are all refused outside the city. Fights are real skirmishes with a `SkirmishCause` and subject (a district, a rival), staged at the district's seat, a rival's town (a park) or the cathedral, and their outcome is read when the battle ends. A raid on the valley is a real fight if the prophet is home, and otherwise settles itself by the strength of those left there.

## Reputation in the city

`CityClimb` is a ladder of its own, earned from the war's deeds. `Reputation.EarnStanding` credits it from either place. Looking into the city finds rivals from level 3, their homes from level 5 and the order from level 9; `Reputation.Exhausted` counts each deed once there is nothing left to do of that kind.
