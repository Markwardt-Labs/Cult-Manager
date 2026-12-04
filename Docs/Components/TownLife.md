# Town life

`Routine`, `TownLife`, `PathFinder`, `Crowds` and `Roadway`: everyone's day, walking it and who can be seen where.

## Routines

A routine is a function of the person, their role and the time, so nothing about a schedule is saved. People on a mission, jailed or hurt are taken out of it.

## Routes

Routes follow a cached A* that prefers sidewalks and crossings over road. They are not saved: after loading, anyone on the way sets out again.

## Speed

Walking speed is set in cells per real second at normal speed, not per game minute, so it looks lifelike whatever the length of a day. Fast forward speeds walking up with the clock, since arriving matters to the rules; traffic is only seen and speeds up at most three times.

Cult members on business walk faster, and faster still once the cult controls the gas station.

## Presence

People indoors are hidden but still counted at their site, which is what door knocking, burglary odds and crowds read.
