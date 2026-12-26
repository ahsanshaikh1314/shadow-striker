"""What the dashboard says that is not about one method: folders, the mechanism map and the home page.
The tours themselves are in tours_play.py and tours_world.py. build.py checks every name against the code."""

from tours_play import TOURS as PLAY
from tours_world import TOURS as WORLD

TOURS = PLAY + WORLD

# Keys are folder paths under Assets/_Game/Scripts, in the order shown.
FOLDERS = {
    "Core": {"title": "Core: the heart", "about": "Shared services that everything uses: the referee ([[GameManager]]), the loudspeaker ([[GameEvents]]), sound, effects, settings and the sheet of rule changes ([[RunModifiers]]). If this were a school, Core would be the office, the bell system and the rule book."},
    "Player": {"title": "Player: your ninja", "about": "Everything about *you*: walking, health, hiding, the dash, the chime and super, your skin and swords, and the camera that follows you."},
    "Guards": {"title": "Guards: the enemies", "about": "The shared guard brain ([[GuardBase]]) and every enemy type, their eyes, their shots and bombs, the alarm, and the warning shapes painted on the floor."},
    "Hazards": {"title": "Hazards: traps and hiding", "about": "Things in a room that can hurt or help you: lasers, turrets and their switches, poison, lightning plates and steam vents to hide in."},
    "Level": {"title": "Level: progress and places", "about": "Saved progress, coins, shops, keys, doors, coins on the floor and the path-finding grid. Much of this belongs to the campaign."},
    "Endless": {"title": "Endless: the roguelike", "about": "The main game being worked on: building rooms forever, the chasing storm, XP, saving, records and the on-screen display."},
    "Endless/Cards": {"title": "Endless/Cards: upgrades", "about": "Every upgrade card, one small class each, plus the card dealer and catalog. A great folder to start reading real code: each card is tiny."},
    "Endless/Bosses": {"title": "Endless/Bosses: the five bosses", "about": "The boss template ([[BossGuard]]), each boss's attack routine, the floor warning shapes and the boss-fight organiser's helpers."},
    "UI": {"title": "UI: screens and buttons", "about": "What you see and tap: the HUD, menus, shops, settings, joystick, buttons and the tutorial teacher."},
    "Editor": {"title": "Editor: the factory", "about": "Code that runs only inside Unity and **builds** the game: scenes, prefabs, rooms, materials, animations, sounds and screens. It is the *source of truth* for all of them."},
}

# The mind map's "how the game plays" branch.
MECHANISMS = [
    {"label": "Start & screens", "kids": [
        {"label": "You press Play", "tour": "boot"},
        {"label": "HUD & menus", "tour": "hud"},
        {"label": "Tutorial", "tour": "tutorial"},
    ]},
    {"label": "You, the ninja", "kids": [
        {"label": "Moving", "tour": "move"},
        {"label": "Dash", "tour": "dash"},
        {"label": "Chime", "tour": "chime"},
        {"label": "Super", "tour": "super"},
        {"label": "Getting hurt", "tour": "hurt"},
    ]},
    {"label": "Sneaking & fighting", "kids": [
        {"label": "Guards seeing you", "tour": "see"},
        {"label": "Hiding in steam", "tour": "hide"},
        {"label": "The takedown", "tour": "strike"},
    ]},
    {"label": "Enemies", "kids": [
        {"label": "Family tree", "tour": "family"},
        {"label": "Boss fights", "tour": "boss"},
        {"label": "GuardBase", "go": "GuardBase", "note": "the shared brain"},
    ]},
    {"label": "Endless world", "kids": [
        {"label": "Endless rooms", "tour": "rooms"},
        {"label": "The storm", "tour": "storm"},
        {"label": "Saving & records", "tour": "endrun"},
    ]},
    {"label": "Growing stronger", "kids": [
        {"label": "XP & cards", "tour": "cards"},
        {"label": "How cards work", "tour": "loadout"},
        {"label": "Card catalog", "go": "CardCatalog"},
    ]},
    {"label": "Behind the scenes", "kids": [
        {"label": "Announcements (events)", "tour": "events"},
        {"label": "Build Everything", "tour": "build"},
        {"label": "A room from text", "tour": "plans"},
        {"label": "Characters", "tour": "looks"},
        {"label": "Campaign (on hold)", "tour": "campaign"},
    ]},
]

HOME_NOTES = [
    "**Shadow Strike** is a mobile game where you are a ninja: sneak up on guards to take them down, dodge the storm, and grow stronger with cards.",
    "All of the game's thinking is written in C# files inside `Assets/_Game/Scripts`. This page reads those files and explains **every method** in plain words.",
    "Words with a dotted underline have a definition: hover or tap them. Anything in a box like [[GameManager]] takes you there.",
]
