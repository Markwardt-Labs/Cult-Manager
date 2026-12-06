# Town life

`PopulationBuilder`, `Timetable`, `Routine`, `TownLife`, `PathFinder`, `Crowds` and `Roadway`: who lives here, everyone's day, walking it and who can be seen where.

## Neighborhoods

Homes follow means. The wealthy live in the manors of Hillcrest, in the northeast; the middle in houses and apartments; the poorer mostly in the trailer park and apartments. Drifters have no home at all: each lies down to sleep on the ground in front of one business, the same one every night, and lounges there between outings. The valley has a handful of them; the city has many. There are more beds than people, and no home holds more than it sleeps. Homes with double bedrooms house couples, who share a family name and know each other as partners; students are single, as is anyone left over, and the wealthy always get a manor. Neighborhoods are not pure: a few homes stand among neighbours of other means.

## Shifts

Everybody with a job has a shift at a real place in town: when it starts, how long it lasts and which days are off. Offices, the college and the mail keep weekday hours. Shops have openers and closers; places that never shut, the plant, the warehouse and the clinic's nurses work three shifts round the clock. Those with no job only have an hour of rising, a few drifters in the evening.

## Four kinds of time

Each day is divided into sleep, time at home, work and time of one's own, hung from when somebody gets up: sixteen hours awake and eight asleep, with free time before a late shift or after any, and the whole day on a day off. Hours vary by some minutes from day to day. Shifts are staggered so that somebody is on their own time at every hour of the week, a handful in the small hours and most of the town of an evening.

Within free time people change their mind every couple of hours, choosing among places then open that suit the hour, the day and who they are, or staying in. Offices that sell nothing over a counter get callers on errands, and half the officers hold the desk while the rest patrol, so that no building stands empty in its business hours. All of it is a function of the person and the time, so only their hours are saved. When many plans change at once, as on the hour, people set out over the next few steps, since finding every route in one frame would stall it. People on a duty or mission, sitting through rites, jailed or hurt are taken out of their day.

## The faithful at home

Once the cult has a roof, followers sleep under it and spend home and free time there instead of about town, indoors or on the ground out front, the latter only by day and in dry weather. Jobs and studies go on as before, and duties fill every waking hour. Where somebody sleeps is worked out from whether they follow and the cult's home, never stored, so whoever is cast out goes back to their own bed.

## Drawing on free time

Nobody is invented to make an activity work. Whatever needs people takes townsfolk who have time of their own and are close enough to come by, indoors or out, and turns them aside from their day for a while. How many there are matters to jobs; duties only show them.

## Routes

Routes follow a cached A* that prefers sidewalks and crossings over road, and end on the exact spot meant rather than the middle of its cell. They go round everything solid without cutting corners; only a bench is stepped into, to sit. Routes are not saved: after loading, anyone on the way sets out again. Everyone else has a routine, duty or mission to send them, so only the prophet's destination is saved. Whoever a save has inside something solid is moved beside it, since the town is rebuilt from the seed and may no longer match.

## Speed

Walking speed is set in cells per real second at normal speed, not per game minute, so it looks lifelike whatever the length of a day. Fast forward speeds walking up with the clock, since arriving matters to the rules; traffic is only seen and speeds up at most three times.

Cult members on business walk faster, and faster still once the cult controls the gas station.

## Traffic

A `Street` defines its own lanes, three each way on a city boulevard, two on an avenue or city street and one on a lesser street, with a sidewalk as wide as the street's `Walk`, and both the painted lines and the cars follow them, so the two cannot disagree. The streets run on past the town, and cars drive in and out from further than the camera can see, so none appears or vanishes in view. Cars keep to the right in the middle of a lane. They do not change lanes between junctions; where there are several lanes, the curb lane turns right and the lanes inside it turn left, except that the middle of three goes straight on, each ending in the matching lane of the crossing street. Cars start in any lane with equal chance, so avenues carry more of them.

`TrafficLights` times every junction, out of step with each other. Both roads are red for a moment between turns, long enough to clear the widest junction. A car stops short of the crosswalk on red, and on amber if it is not about to cross; it also waits on green while there is no room beyond the junction. It keeps its distance from the car ahead, and stops for crossing traffic or somebody on foot just in front. Only that last kind of wait runs out after a few seconds, so that nothing can jam the town for ever. A turn is not taken if somebody is where it would end.

## Presence

People indoors are hidden but still counted at their site, which is what door knocking, burglary odds and crowds read. Somebody at a building but working outside it, or answering its door, is seen in the street.
