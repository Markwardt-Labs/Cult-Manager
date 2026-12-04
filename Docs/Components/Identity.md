# Identity

`CultIdentity`, `IdentityCatalog`, `Dye` and `Livery`: what the player calls the cult and how it and its prophet look.

## What can be chosen

The cult's name, one of eight symbols, and the colors of its cloth, trim and robes; the prophet's name, whether they are a man or a woman, one of four hair styles for either, hair color and skin. It is cosmetic: no rule reads it except to dress the prophet. It is part of the saved game, and can be changed at any time; the prophet keeps their stage of dress.

## Colors

The generators mark each pixel the player may recolor with the part it belongs to, stored in its alpha (255 less the part). The default colors look as drawn; any other color replaces the drawn one while keeping each pixel's shading. Recoloring at run time keeps one copy of the art however many colors there are.

The marks only survive a lossless import without premultiplied alpha. The part numbers and drawn colors are written in both the generators and the game and must agree.

## Symbols

A symbol changes shape, not just color, so everything that bears one is drawn once for each, under `Assets/Cult/<Symbol>/`.

## Prophet

Every appearance is its own set of three rows on the people sheet, one per stage of dress, so a person's look stays a single number like everybody else's.

## Repainting

The livery hands out one texture per picture and repaints it in place on a change, so sprites already in the world or the interface follow without being rebuilt. The interface theme takes its button and trim colors from the cult the same way.

## Names in text

Text that names the cult or the prophet is written with `{cult}` and `{prophet}` and filled in when shown. Text about the prophet avoids gendered words.
