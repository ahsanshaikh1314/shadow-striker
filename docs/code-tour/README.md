# Code tour

A plain-English, interactive tour of every script in `Assets/_Game/Scripts`.

Open [`shadow-strike-code-tour.html`](shadow-strike-code-tour.html) in a browser. It is one file, works offline and sends nothing anywhere. Which methods and tours you have finished is remembered in that browser only.

| Where | What you find |
|---|---|
| Guided tours | 23 animated walk-throughs (start with "You press Play"), each with a short quiz |
| The tree on the left | Folder, file, class, method |
| Mind map | The same as branches you open, plus "how the game works" |
| Who uses whom | Which folders and classes lean on which |
| Loudspeaker | Every `GameEvents`-style announcement, who shouts it and who listens |
| Search (`Ctrl+K`) | Any method, class or word |

## After the code changes

    python docs/code-tour/build.py

It needs Python 3, the .NET SDK, and Unity to have compiled the project once (it reads the compiler settings Unity leaves in `Library/`). It does not start Unity or touch `Assets/`, so the editor can stay open.

It reports:

- **missing**: a new method or type with no explanation. Add one in `notes/`.
- **changed since explained**: the code is not what it was when the explanation was written; its page says so. Re-read the explanation, fix it, then run `build.py --accept`.
- **broken link**: a `[[Name]]` that points at nothing.

An explanation looks like this (in any file in `notes/`):

    @@ Endless/Loadout.cs
    ## Loadout
    - Equip: Takes a sword and shows it in your hands.

`~` starts a "picture it" comparison for a type and `*` explains a field. Tours and folder descriptions are in `content/`, the page itself in `web/`.

## What it does not do

- The explanations were written from reading the code, not from playing the game.
- Only methods are flagged when code changes. Tours and type descriptions have to be kept right by hand.
