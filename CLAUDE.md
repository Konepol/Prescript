# Prescript: project rules

Solo first-person narrative fan game set in Project Moon's City: you are an Index Proselyte for one night, given six Prescripts, with two endings. Free on itch.io. Deadline Dec 20, 2026.

- Repo root `G:\GameProject\Prescript`; Unity project in `PrescriptGame` (Unity 6000.5.9f1, URP, Forward+, no Unity Cloud link). No git remote.
- Design docs, newest wins where they disagree:
  - `Prescript GDD.md`: the developer's own document.
  - `Prescript Art Bible.md`: overrides the GDD's art section.
  - `Prescript Riddles.md`: slip wording, clues and loopholes.
  - `Prescript Mechanics Research.md`: canon research and the mechanics it changed.
- How to build, test and ship: the `prescript-dev` skill in `.claude/skills/`.

## Rules about these rules
- Before adding to or changing this file, the skill, the design docs or memory, show the developer the exact wording and wait for their OK.
- `Prescript GDD.md` may be edited or committed only after the developer confirms that specific change.

## Prescripts and results
- A Prescript not carried out is failed in the game's logic, but the game never shows or says so: no "failed", "voided", "UNFULFILLED", counters or stamps on screen. The player only sees the world react.
- The slip shows only the order, the gold seal and a deadline bar with no numbers. On any outcome it crumbles away the same way.
- The end card shows the ending, Grace and time, never counts of carried-out or not.
- A right answer gets a clear reaction from the world (a bow, a bell, a light changing). A wrong one gets silence or stares.
- Time and weather follow results: afternoon (intro to P2), golden hour (P3), dusk (P4), night and rain from P5 on a clean run. Each failed Prescript brings the rain sooner.

## Riddles
- Every slip, P1 to P6 and the replacements, is a light riddle whose answer can be seen nearby.
- A riddle can have no loophole, one or several. P5 and P6 do not default to none.
- The player can ask Celine to interpret a riddle; it costs Grace.
- Slips arrive in odd ways, each set up by the step before (baked into the bread, tied to the dog's collar).
- Every Prescript action is physical and committed, with its own rhythm; stopping or letting go fails it. Example: E kneels you by the dog, then E per pet; pause too long and the dog leaves.

## Story
- The Index never says a name or gives a reason. Its wording points so clearly at one person that it can only mean them: "the hands that kneaded your bread" is Hwan.
- The player's goal is the promotion. Progress shows only through Celine's short remarks and extra cloak fabric on the sleeve. No rival.
- Pip gets Prescripts too and does them beside the player, reading them aloud.
- Pip's wrong: at dusk Pip tears a slip to warn Hwan, and the player sees it. P6 is the Index's answer.
- P5 strike: cut to black, then the player stands outside in the rain while the bakery light goes out.
- Ending A is the promotion: the blindfold comes off and you get a personal blade.
- Only locals under Index protection follow Prescripts.
- Chase: one catch ends the night (CAUGHT card), and the chase start must be unmistakable.

## Guide
- Shown only when the player is lost: a straight floating line toward the area, ending at a ring around it. Never points at the exact target.
- While a slip is waiting, the HUD says "find the next Prescript", and the slip highlights when the player is near.

## Look
- Low-poly world and people, painted with the developer's ToonShade shader (from `G:\Unity Projects\Unity 6.5\ToonShade`) plus ink outlines. Grimy noir Backstreets, cramped and cluttered; mood reference is Library of Ruina's Backstreets, but no Project Moon assets. Gold is only for the Index.
- Claude models every character, building and prop in Maya, by script in `Art/Maya`, and paints them there; Unity only places them and adds the outlines and highlights.
- Faces are separate eye and mouth images floating in front of the head, Roblox-style, with a blink and expression swaps at story beats.
- Stylized adult proportions, about six heads tall.
- Proselytes: no hood; short white cloak with a stand-up collar to the chin and gold trim, on bones so it swings; black blindfold with gold trim; longsword sheathed at the hip, drawn only while attack is held.
- Celine: a Proxy's black three-piece suit and gloves under a long, open white cape with a gold collar; no blindfold; longsword.
- Subtitles at the bottom; on story lines the camera turns to the speaker for about half a second, then lets go.
- Music is only a low ambient drone at key beats. Any free font is allowed (Noto family, for Thai).

## Rules for building
- Each character is one connected model. Anything that comes off stays a separate piece: swords, sheaths, held items, things removed in the story, and the face images.
- Parts of a model should not clip through each other, or only slightly.
- Show one small sample first. Move to a bigger sample or a rollout only after the developer confirms that style.
- Every element placed in the game (buildings, props, people, lights) is a clean, usable model, ideally a prefab, that can be moved, rotated and scaled by hand in Unity, and a rebuild keeps those changes. The meshes themselves needn't be editable in Unity; they are built in Maya. (The hub builder still deletes and rebuilds the whole scene, so this is open work.)
