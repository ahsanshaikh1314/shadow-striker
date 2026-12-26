# Code tour

A plain-English, interactive tour of every script in `Assets/_Game/Scripts`, with recipes for changing how the game behaves.

Open [`shadow-strike-code-tour.html`](shadow-strike-code-tour.html) in a browser. It is one file, works offline and sends nothing anywhere. Which methods and tours you have finished is remembered in that browser only.

| Where | What you find |
|---|---|
| Guided tours | 22 animated walk-throughs (start with "You press Play"), each with a short quiz |
| Change it | 33 recipes ("never lose health", "remove the death animation"...), every tunable number with its current value, and a challenge quiz |
| The tree on the left | Recipes, folder, file, class, method |
| Mind map | The same as branches you open, plus "how the game works" |
| Who uses whom | Which folders and classes lean on which |
| Loudspeaker | Every `GameEvents`-style announcement, who shouts it and who listens |
| Search (`Ctrl+K`) | Any method, class, recipe, setting or word |

## After the code changes

    python docs/code-tour/build.py

It needs Python 3, the .NET SDK, and Unity to have compiled the project once (it reads the compiler settings Unity leaves in `Library/`). It does not start Unity or touch `Assets/`, so the editor can stay open.

It reports:

- **missing**: a new method or type with no explanation. Add one in `notes/`.
- **changed since explained**: the code is not what it was when the explanation was written; its page says so. Re-read the explanation, fix it, then run `build.py --accept`.
- **broken link**: a `[[Name]]` that points at nothing, or a recipe whose line of code is no longer there (its page says so too).

After changing a recipe, or code that a recipe quotes, also run:

    python docs/code-tour/build.py --try-recipes

It applies every recipe's "change it to" text to a copy of the code and compiles it. It proves the code is valid, not that the game then behaves as the recipe says.

An explanation looks like this (in any file in `notes/`):

    @@ Endless/Loadout.cs
    ## Loadout
    - Equip: Takes a sword and shows it in your hands.

`~` starts a "picture it" comparison for a type and `*` explains a field. Recipes and the list of numbers are in `content/recipes.py`, the challenge in `content/challenge.py`, tours and folder descriptions in the other `content/` files, the page itself in `web/`.

## What it does not do

- The explanations and recipes were written from reading the code. No recipe has been tried in the running game.
- Tours, quizzes, type descriptions and a recipe's "watch out" notes are not flagged when the code changes; keep them right by hand.
