# API

The game publishes no library API. This describes the surface the interface uses to drive the rules, all of it internal services resolved by injection.

## Shape

`IGameSession` holds the game: `State` (everything saved) and `Town` (rebuilt from the seed). `ISimulation.Tick` moves it forward. The interface only reads state, calls commands and listens for events.

## Flow

1. `IGameSession.New(seed, identity)` or `Restore(state)` starts a game; `Adopt(identity)` renames and redresses the cult during one.
2. Each frame the composition root calls `ISimulation.Tick` while the game scene is showing.
3. A tick advances the clock (raising hour and day events), walks people along their routines, carries missions, fights and reputation on, and moves traffic. While paused it only checks whether the reputation level is filled, so what is done then counts at once.
4. Results surface as events: `IJournal.Written`, `ISignals`, `IProgression.Advanced` and `Won`, and `IHappenings.Arose`, which asks for an answer through `Choose`.

## Commands

Commands that can be refused have a matching query returning the reason, or null (`IMissionBoard.Refusal`, `TargetRefusal` and `OrderRefusal`, `IDuties.Refusal`, `ISorcery.Refusal`, `IHeadquarters.ExpandRefusal` and `FitRefusal`, `IDarkArts.Refusal` and `PromoteRefusal`, `IHoldings.Refusal`, `IHappenings.Refusal`), so a button can be disabled with its explanation.

Missions are ordered two ways: `IMissionBoard.Launch` with a chosen target and team, or `Order` for one-click actions, which sends whoever is best placed. `Repeat` sends a planned mission as it last went (`Next` and `RepeatRefusal` say how and whether), `Sacrifice` leads chosen followers to the offering, and `Expected` says how many a gathering would invite.

`IDuties` assigns and stops continuous activities: `Assign` for one person, `Add`, `Remove`, `AssignRest` and `StopAll` for followers by kind, with `Best` naming who suits one, `Waiting` why somebody is held up and `Hourly` what everything under way brings. `Assign` and `Stop` carry the player's word and end any rounds; `Continue` and `Conclude` are how work moves on without ending them. `ICourtship` holds the list of prospects (`Add`, `Remove`, `Likeliest`), says whether there is one yet (`Open`), sends an Acolyte down it (`Begin`, `End`, `RoundsRefusal`), says where each stands (`Standing`, `Words`) and moves rounds on (`Update`). `IDutyRules` gives where each can be done, who is fit to take it, what it yields and uses and its arrest risk.

`ILedger` words the forecasts the interface shows on hover, `ISupply` adds up what a day brings and takes of each commodity, `IDailyRound.Spirits` gives the coming loyalty change with its causes, `IGuide` follows the `Lead` of a way to earn reputation, `INeeds` what somebody lacks and what meets it and `IChronicle` the tally of deeds. `IWardrobe` says what somebody has on.

`IJournal.Write` takes an optional person or site, which `IGlance` turns into a page and a camera move. `ISignals.Said` carries remarks too slight for the journal, and `Floated` what changed for somebody, to be drawn where they are.

## Sky

`IWeather` gives the sky at any time and when it next changes; `IAlmanac` says whether the market is on and words what today is like.

## Finished work

`ISignals.Completed` is raised when a mission finishes or work on a person comes to an end or a milestone, which the simulation may use to end a fast forward.

## Trouble

Rules call `ISignals.Alarm` for bad news worth stopping a fast forward. The simulation acts on it at the end of the tick, according to the player's preferences.

## Holding time

Anything modal calls `ISimulation.Hold` and later `Release`; holds are counted.
