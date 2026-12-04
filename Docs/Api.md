# API

The game publishes no library API. This describes the surface the interface uses to drive the rules, all of it internal services resolved by injection.

## Shape

`IGameSession` holds the game: `State` (everything saved) and `Town` (rebuilt from the seed). `ISimulation.Tick` moves it forward. The interface only reads state, calls commands and listens for events.

## Flow

1. `IGameSession.New(seed, identity)` or `Restore(state)` starts a game; `Adopt(identity)` renames and redresses the cult during one.
2. Each frame the composition root calls `ISimulation.Tick` while the game scene is showing.
3. A tick advances the clock (raising hour and day events), walks people along their routines, carries missions, fights and stage progress on, and moves traffic. While paused it only checks stage progress, so what is done then counts at once.
4. Results surface as events: `IJournal.Written`, `ISignals`, `IProgression.Advanced` and `Won`, and `IHappenings.Arose`, which asks for an answer through `Choose`.

## Commands

Commands that can be refused have a matching query returning the reason, or null (`IMissionBoard.Refusal`, `TargetRefusal` and `OrderRefusal`, `ISorcery.Refusal`, `IHeadquarters.ExpandRefusal` and `FitRefusal`, `IDarkArts.Refusal` and `PromoteRefusal`, `IHoldings.Refusal`, `IHappenings.Refusal`), so a button can be disabled with its explanation.

Missions are ordered two ways: `IMissionBoard.Launch` with a chosen target and team, or `Order` for one-click actions, which sends whoever is best placed. `Repeat` sends a planned mission as it last went (`Next` and `RepeatRefusal` say how and whether), `Sacrifice` leads chosen followers to the offering, and `Expected` says how many a gathering would invite. `IDuties` assigns repeating work, and `Waiting` explains why somebody with a duty is not out on it. `ILedger` words the forecasts the interface shows on hover, `IDailyRound.Spirits` gives the coming loyalty change with its causes, `IGuide` follows an objective's `Lead` and finds the nearest stranger, `INeeds` what somebody lacks and what meets it, `ICircles` who knows whom and `IChronicle` the tally of deeds.

`IJournal.Write` takes an optional person or site, which `IGlance` turns into a page and a camera move. `ISignals.Said` carries remarks too slight for the journal, and `Floated` what changed for somebody, to be drawn where they are.

## Sky

`IWeather` gives the sky at any time and when it next changes; `IAlmanac` says what today means for takings, in numbers and in words.

## Finished orders

`ISignals.Completed` is raised when a mission that was not a standing duty finishes, which the simulation may use to end a fast forward.

## Trouble

Rules call `ISignals.Alarm` for bad news worth stopping a fast forward. The simulation acts on it at the end of the tick, according to the player's preferences.

## Holding time

Anything modal calls `ISimulation.Hold` and later `Release`; holds are counted.
