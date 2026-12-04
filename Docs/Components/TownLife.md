# Town life

`Routine`, `TownLife`, `PathFinder`, `Crowds` and `Roadway`: everyone's day, walking it and who can be seen where.

## Routines

A routine is a function of the person, their role and the time, so nothing about a schedule is saved. People on a duty or mission, sitting through rites, jailed or hurt are taken out of it.

## Routes

Routes follow a cached A* that prefers sidewalks and crossings over road, and end on the exact spot meant rather than the middle of its cell. They are not saved: after loading, anyone on the way sets out again.

## Speed

Walking speed is set in cells per real second at normal speed, not per game minute, so it looks lifelike whatever the length of a day. Fast forward speeds walking up with the clock, since arriving matters to the rules; traffic is only seen and speeds up at most three times.

Cult members on business walk faster, and faster still once the cult controls the gas station.

## Traffic

A `Street` defines its own lanes, two each way on an avenue and one on a lesser street, and both the painted lines and the cars follow them, so the two cannot disagree. Cars keep to the right in the middle of a lane. They do not change lanes between junctions; where there are two lanes, the curb lane turns right and the lane by the center line turns left, each ending in the matching lane of the crossing street. Cars start in any lane with equal chance, so avenues carry more of them.

`TrafficLights` times every junction, out of step with each other. Both roads are red for a moment between turns, long enough to clear the widest junction. A car stops short of the crosswalk on red, and on amber if it is not about to cross; it also waits on green while there is no room beyond the junction. It keeps its distance from the car ahead, and stops for crossing traffic or somebody on foot just in front. Only that last kind of wait runs out after a few seconds, so that nothing can jam the town for ever. A turn is not taken if somebody is where it would end.

## Presence

People indoors are hidden but still counted at their site, which is what door knocking, burglary odds and crowds read. Somebody at a building but working outside it, or answering its door, is seen in the street.
