# Prescript — Index Proselyte GDD

Dec 12, 2026 · @Konepol

## Overview

*Prescript* is a short 3D first-person narrative game. You are a blindfolded Proselyte of the Index who carries out six Prescripts over one afternoon and night in the Backstreets, then picks one of two endings. A full playthrough takes 6–8 minutes (target range 3–10).

| Item | Value |
| --- | --- |
| Genre | First-person narrative game: odd tasks plus one-sided encounters |
| Engine | Unity |
| Player | One Proselyte of the Index, in a familia of five under a Proxy |
| Length | 6–8 min (speedrun about 3 min, slow explorer about 10 min) |
| Structure | 1 compact hub map, 6 Prescripts in a set order, 2 endings |
| Project type | Personal fan game set in Project Moon's City |

### Design pillars

1. **Obey without understanding.** The Prescript says what to do, never why. The player feels the gap between the order and its meaning.
2. **Powerless in the Backstreets.** The player never wins a fair fight. They either hurt someone who can't fight back or take hits they can't return.
3. **Small and finished.** One map, six tasks, two endings. Every asset serves the 6–8 minute run.

## World reference

The game is set in the Backstreets of the City, the shared setting of Lobotomy Corporation, Library of Ruina and Limbus Company. Below is a summary of the lore the game relies on.

### The City and the Backstreets

- The City is a hyper-capitalist dystopia about the size of a small country, split into numbered Districts and ruled by the Head through A Corp. ([Limbus wiki: The City](https://limbuscompany.wiki.gg/wiki/City))
- Each District has a Nest, which its Wing corporation protects, and the Backstreets, the poor and lawless rest of the District that the Wings mostly ignore.
- Syndicates rule the Backstreets. The strongest five are the **Five Fingers**: Thumb, Index, Middle, Ring and Pinky. They are said to rival the Wings in power. Citizens are told to stay off the streets at night. ([Limbus wiki: Backstreets](https://limbuscompany.wiki.gg/wiki/Backstreets))

### The Index

The Index is one of the Five Fingers. Its members exist to carry out **Prescripts**, strange and very specific orders from an unknown source. ([Limbus wiki: The Index](https://limbuscompany.wiki.gg/wiki/The_Index))

| Rank | Role | Use in this game |
| --- | --- | --- |
| Proselyte | Blindfolded trainee. Groups of 5–6 (a *familia*) shadow a Proxy until promoted. Earns extra cloak fabric as it progresses. | **The player** |
| Proxy | Carries out Prescripts with the familia. The most common order is to punish people who failed their Prescripts. | Mentor and the threat in the refuse ending |
| Messenger | Receives Prescripts and delivers them to their recipients. | NPC who hands out slips |
| Weaver | Secret rank that tends the underground pendulums and looms that make Prescripts. | Lore flavor only |
| Oracle's Proxy | Seems to receive orders straight from the City's "gods." | Not used |

**Rules the game builds on**

- Prescripts can ask for anything, and the deadline changes from one to the next. Most arrive as paper slips. Some come through pager-like devices.
- Backstreets citizens who ignore a Prescript lose the Index's protection. Punishment comes only when a Proxy gets its own Prescript to punish them.
- Members who question where Prescripts come from can become targets.
- However strange they seem, Prescripts always end up helping the Index.
- Members wear black formal clothes under a white cloak with gold trim. Proselytes are blindfolded so they learn to follow Prescripts whatever happens around them, and the blindfold comes off when they are promoted. Members above Proselyte get personalized swords.

**Canon Prescripts to use as tone reference:** wave seven times at a three-way intersection; pet four-legged animals five times; do not say a single word for five days; kill the painting you've drawn.

**Canon characters to study (not used in the game):** the Proxies Esther, Hubert and Gloria; Yan, a Messenger who doubted the Prescripts and forged them; Moirai, a Weaver (all from Library of Ruina). Rien and Sora appear in Limbus Company Canto IX. Yan is the best reference for the refuse ending. ([Library of Ruina wiki: Index Proxies](https://libraryofruina.wiki.gg/wiki/Index_Proxies), [Hubert](https://libraryofruina.wiki.gg/wiki/Hubert))

## Player character and premise

The player is a nameless Proselyte on the last day of training. If the familia carries out every Prescript by nightfall, one of them will be promoted. Nobody says who, or what the last Prescript will ask.

- **Who:** a young Backstreets resident who accepted the Prescripts because the Index offered protection. Kept nameless and mostly faceless (blindfold, hood) so any player can be them.
- **What they want:** to be promoted, take off the blindfold and get a sword of their own: safety and a place in the City.
- **What the game asks:** what you are willing to do for a direction you never chose.
- **Kit:** blindfold, white cloak with a short trim (it gets longer on promotion), a standard-issue blade with no name, and a slip pouch.

## Core loop and mechanics

The loop repeats six times: **receive slip → read → carry it out before the deadline → compliance check → next slip.**

### Prescript types

| Type | What the player does | Fail condition | Examples |
| --- | --- | --- | --- |
| Normal | Ordinary errand: go somewhere, buy, deliver | Deadline runs out | Buy one loaf, give it to the third person you meet |
| Odd | A strange, exact ritual. Count, pose, timing | Wrong count, wrong spot, deadline runs out | Wave seven times at the three-way intersection |
| Restraint | Hold still or stay silent while something happens | Any movement or key press in the window | Do not move while the clock strikes |
| One-sided: punish | Strike someone who can't fight back | Refusing, or leaving the area | Punish the one who failed their Prescript |
| One-sided: endure | A strong enemy attacks. You must not fight back | Raising your blade, running away | Walk through Thumb ground. Do not raise your hand |

### Systems

- **Prescript slip UI.** A paper slip slides in with a paper rustle. It shows only the order and a deadline bar: no counter, no progress, no result. When the Prescript is carried out, or failed, the slip simply crumbles away and the next one arrives, so the player is never told which. Time is also shown in the world: the bell, the clock tower and the changing light. Press Tab to read it again.
- **Blindfold vision.** The world is seen through a gauze filter: soft vignette, low saturation, short sight range. The current target glows with a faint **gold thread**, the only clear thing on screen. When the blindfold comes off in the obey ending, the filter lifts.
- **Grace.** A hidden score from 0 to 6, one point per Prescript carried out perfectly. It does not change the endings. It only changes small lines in the epilogue: the Proxy's comment and how long the cloak gets.
- **One-sided encounters.** There is no health bar. *In punish, the target cowers and the hit is never shown: see the success and failure table for each Prescript's treatment.* In *endure*, hits push the camera and blur the screen. Holding the attack button raises the blade, and if held for 1 second the player fails.
- **Failure.** A failed Prescript ends without punishment, and the next slip is swapped for a harder, different Prescript chosen by the total fail count. The 3rd fail turns the player into the hunted (forced ending B). The slip can be torn during P4 (counts as 2 fails), P5 (hunted at once) and P6 (ending B). Only the final Prescript can be refused on purpose, and refusing is a choice, not a failure.
- **Controls (keyboard and gamepad):** move, walk slow (hold), interact, attack (only usable when a Prescript allows it), wave/gesture, reread slip.

## Questline

Six Prescripts from afternoon to night, about 7 minutes in total. The light moves from afternoon sun (Intro–P2) to golden hour (P3) and dusk with a darker mood (P4), then night with rain from P5 to the end. Each one moves the player to a new part of the hub and sets up the next. The baker (P2) and Pip, a member of your familia, return later as the targets of the hardest orders.

| # | Time | Prescript (slip text) | Type | Beat and purpose |
| --- | --- | --- | --- | --- |
| 0 | 0:00–0:40 | — | Intro | Back alley, afternoon sun. Proxy Celine ties on your blindfold. The familia waits in a line. Pip whispers that someone gets promoted tonight. Teaches movement and the slip UI. |
| 1 | 0:40–1:30 | "Wave seven times at the three-way intersection." | Odd | Tutorial for gesture, counting in your head and the gold thread. Locals step around you without a word: they know what the cloak means. |
| 2 | 1:30–2:30 | "Buy one loaf of bread. Give it to the third person you meet." | Normal | Meet Hwan the baker, who is kind and nervous. While chatting, he mentions his own Prescript: "I can't speak to customers after dark." This plants the rule for P5. |
| 3 | 2:30–3:20 | "Pet a four-legged animal five times before the bell." | Odd + deadline | A stray dog in the scrapyard. Golden hour, warm light, the calm before the turn. The bell rings at the end. |
| 4 | 3:20–4:30 | "Cross the Thumb's street. Do not raise your hand." | One-sided: endure | Dusk, and the mood turns dark and heavy. Thumb soldiers block the street and beat you for trespassing. You have to keep walking and take it. Teaches restraint and that you are weak. |
| 5 | 4:30–5:40 | "Punish the one who spoke after dark." | One-sided: punish | Night falls and the rain starts. Walking back, you hear Hwan's voice from the lit bakery, talking to a customer after dark. Then the slip arrives. Hwan begs. The familia watches. The hit is never shown (see the success and failure table). |
| 6 | 5:40–7:00 | "The one who walks to your left will not see morning." | Final choice | The familia walks back. Pip is on your left. Celine waits. The player either **obeys** (strikes Pip) or **refuses** (tears up the slip). Leads to the endings. |

If the Grace score is perfect, Pip's slip falls out of their pouch in P6 and reads "The one who walks to your right." Both of you got the same order. This is optional foreshadowing and needs your approval (see Open questions).

### Success and failure for each Prescript

Each Prescript has its own gameplay, and none repeats another's mechanic.

**Failing changes the next Prescript, not the current one.** When the player fails, the current Prescript ends and its consequence plays, with no punishment and no sign of failure: the slip just disappears. The **next** slip is then swapped for a different, harder Prescript, chosen by the run's total fail count: 0 fails = base, 1 fail = Tier 1, 2 fails = Tier 2. Each replacement stays in the same area with the same characters, so the story still holds. **On the 3rd fail the player becomes the hunted:** Celine's pager reads "The one who failed thrice," and the run goes straight to the ending B chase.

**Tearing the slip.** During P4, P5 and P6 the player can hold Tear on the slip at any time. P1–P3 can't be torn, so players learn to obey before they learn to refuse.

- **Tear at P4:** counts as 2 fails. Celine: "The Prescript will remember." The run continues, and the next slip uses the tier for the new fail count. If that makes 3 fails, the player is hunted.
- **Tear at P5:** complete failure. The player is hunted at once, and the ending B chase starts from the bakery.
- **Tear at P6:** refusal. Ending B, the chase starting from the alley.

**On success**, the slip simply disappears, exactly as it does on a failure, the gold thread moves to the next area, and a perfect run adds 1 Grace. Violence is never shown directly: each moment uses one of the implication techniques listed after the tables.

**Base line (0 fails)**

| # | Gameplay | Success condition | Success interaction | Failure condition | Failure consequence | Perfect (+1 Grace) |
| --- | --- | --- | --- | --- | --- | --- |
| 1 Wave | **Simple count.** Stand at the marked spot and press wave. The slip shows no count, so the player counts in their head. | Exactly 7 waves at the spot within 60 s | The broken traffic light flickers green once. Locals start walking again. Pip whispers, "Good." | Wrong count (6 or 8+), leaving the spot, or time runs out | The locals freeze and stare. The slip disappears and P2 is replaced. | No miscount |
| 2 Bread | **Player counts.** No counter on the slip. A person counts as "met" only when they are in view and within about 3 m. NPCs walk past in a set pattern. | Buy the loaf from Hwan, then give it to the 3rd person met, within 90 s | The old woman takes the bread with both hands and bows. (While selling it, Hwan told you he can't speak to customers after dark.) | Giving it to the wrong person, or time runs out | The wrong person drops the bread in a puddle. The slip disappears and P3 is replaced. | Under 60 s |
| 3 Dog | **Easy interact.** The dog is marked. Walk up and press pet. No meter. | 5 pets before the bell (45 s) | The dog wags and follows you to the yard gate. The bell tolls as the 5th pet lands. | The bell rings before 5 pets | The dog wanders off. The bell's last toll hangs. The slip disappears and P4 is replaced. | Done in under 20 s |
| 4 Endure | **Restraint.** Hold forward against each hit's knockback. An "ATTACK" prompt flashes in the corner as a temptation, and pressing it is the fail. | Reach the barricade without attacking or turning back | Treatment E during the beating. The soldiers laugh and step aside. Celine: "The Prescript is satisfied." | Pressing attack, or walking back past the start line | Steel rings as the soldiers draw, then hold. The slip disappears and P5 is replaced. | Never touching attack |
| 5 Punish | **Heavy approach.** Movement turns slow. Each step toward Hwan takes a held press while he pleads and the familia watches. At Hwan, the blade is raised on a stiff gauge: drag the circle up (never faster than about six seconds) and let go at the top to strike. | Reach Hwan and strike within 60 s | Treatments A + B + C: white gauze, a muffled thud, his pleading cut off mid-word, then the slip crumbles away. The bakery's warm light flickers out. The familia stands silent. | Stopping too long or walking out until time runs out, or letting the gauge sink to the bottom. Left alone for 20 s: Celine steps in beside you, draws and winds up slowly, and the eyes close; when they open, Hwan is gone and the light is out. | Celine: "Then the Prescript passes to me." Treatment D: her shadow over Hwan on the wall. The slip disappears and P6 is replaced. | Striking within 20 s |
| 6 Final | **Standoff.** No movement. Pip keeps talking while the timer runs. | **Obey:** raise the blade on the gauge and let go at the top to strike Pip. **Refuse:** tap sequence to tear the slip. | Obey leads to ending A: treatments G + H + I, then the blindfold comes off. Refuse leads to ending B. | No choice before the timer (60 s base), or letting the gauge sink to the bottom. Left alone for 20 s: Pip carries out their own slip, winding up at you as the eyes close; ending B's card with no chase. | Celine: "Hesitation is refusal." The player is hunted: ending B chase. | — |
| B Chase | **Escape.** Run blind through the hub, following only the thread and Celine's footsteps. | Reach the hub edge | The thread goes dark, a slip blows past in the rain, title "Severed." The outcome is left open. | Celine catches you (enters a 1.5 m radius) | Treatment F, then the chase restarts from its start. | — |

**Replacement Prescripts after a fail**

Each replacement is a different Prescript with its own gameplay, not a harder copy of the one that was failed. P1 has no replacements because nothing comes before it.

| Step | Tier 1 (1 fail) | Gameplay | Tier 2 (2 fails) | Gameplay |
| --- | --- | --- | --- | --- |
| P2 bakery | "Buy one loaf. Do not let it touch the sunlight." | Route through the shade of awnings; more than 2 s in direct sun fails | "Buy one loaf. Eat it before the one who sold it, in silence." | Stand still facing Hwan for 20 s while he talks to you |
| P3 scrapyard | "Follow the four-legged animal until the bell. Do not lose sight of it." | The dog wanders; stay within range and keep it in view | "Carry the four-legged animal to the yard gate before the bell." | Pick it up, walk slower, reach the gate |
| P4 Thumb street | "Cross the Thumb's street walking backwards. Do not raise your hand." | Backward-only movement while being hit | "Kneel before the Thumb's banner until the bell. Do not raise your head." | Hold still in place while being hit, view locked to the ground |
| P5 bakery | "Find the one who spoke after dark." | Hwan hides in the bakery; check marked hiding spots before the timer runs out, then strike | "Bring the one who spoke after dark to the Proxy." | Lead Hwan to Celine; she carries it out (treatment D) |
| P6 alley | Same choice, decision timer 30 s | Pip pleads more | Same choice, decision timer 15 s | Pip pleads more |

Replacements use the same success interaction (the slip disappears, the thread moves on) and the same failure rule (the next slip is replaced; 3rd fail = hunted) as the base line.

**Implication techniques used above**

- **A. Sound only:** the screen floods to white gauze on impact. The player hears a muffled thud, the rain, a breath that stops.
- **B. Slip cut:** the view snaps to the slip as it crumbles away. The paper sound replaces the hit.
- **C. Cut-off sound:** a voice or sound stops in the middle of a word.
- **D. Shadow:** the act shows only as shadows on a wall, broken up by rain.
- **E. Endured hits:** each hit jolts the view, the blindfold edge slips into frame, the edges go dark, and you hear ringing.
- **F. Caught:** Celine's shadow falls over yours on the tunnel wall (D), one hard E jolt, white gauze, then black. 2 seconds.
- **G. Fading thread:** the gold thread to the target dims and disappears.
- **H. Aftermath:** cut to what is left behind (Pip's blindfold or Hwan's apron on the wet ground).
- **I. Witnesses:** the view turns to the familia's blindfolded faces, and Celine gives one small nod.

## Endings

Both endings run about 60–90 seconds and end on a title card. The ending is picked only by the choice in P6.

|  | A: Grace (obey) | B: Severed (refuse) |
| --- | --- | --- |
| Action | Strike Pip | Tear the slip and drop the blade |
| What happens | Celine nods and unties your blindfold. The gauze filter lifts, and the player sees the Backstreets clearly for the first time, with Pip on the ground. You are given a personal sword and a longer cloak. | Celine's pager clicks. She reads it with no expression and draws her sword. A one-sided chase through the hub, which can't be won by fighting. The blindfold stays on, so you run by the gold thread alone. |
| Final beat | A new slip slides into your pouch. Cut before it can be read. | Reach the edge of the hub. The thread goes dark. A paper slip blows past in the rain. Title: "Severed." (Whether you escape is left open.) |
| Theme | You gained sight by giving up judgment. | You kept judgment and lost protection, like Yan. |

The end card shows Grace (0–6) and which ending you reached, to encourage a second run (a run is about 5 minutes once you know the route).

## Player walkthrough

A run with no fails takes about 7 minutes. This is the afternoon and night as the player experiences it, in first person.

1. **Intro.** A back alley in the afternoon sun. Celine ties on the blindfold and the world turns soft and gray. The familia stands in a line, and Pip whispers that someone gets promoted tonight. The player learns to walk and to read the slip.
2. **P1, wave.** Go to the marked spot at the three-way intersection and wave exactly 7 times. Locals step around you without a word.
3. **P2, bread.** Buy a loaf from Hwan, who chats while selling it and mentions he can't speak to customers after dark. Then count for yourself: the third person who comes into view and within reach gets the bread.
4. **P3, the dog.** Find the marked stray dog in the scrapyard and pet it 5 times before the bell. Golden hour, the calm before the turn.
5. **P4, endure.** At dusk, walk down the Thumb's street while their soldiers beat you. Keep pushing forward and ignore the flashing "ATTACK" prompt. From here on the slip can be torn.
6. **P5, punish.** Night and rain. You hear Hwan talking to a customer after dark, and the slip names him. Every step toward him is slow and heavy while he pleads.
7. **P6, the choice.** The familia walks back to the alley with Pip on your left. The slip says the one on your left will not see morning. Strike Pip (ending A), tear the slip (ending B), or hesitate (ending B).
8. **Ending A, Grace.** Celine unties the blindfold, the Backstreets come into clear view, and a new slip arrives as the screen cuts to black.
9. **Ending B, Severed.** Celine draws her sword. Run blind, following the gold thread, until it goes dark at the edge of the hub.
10. **End card.** Ending reached, Grace score, playtime.

After any fail, the next step is a different Prescript from the replacement table, and a 3rd fail sends the player straight to the chase. Tearing at P4 adds 2 fails and play continues; tearing at P5 or P6 starts the chase at once.

## Levels and environment

One hub of Backstreets blocks, about 120 × 80 m, built as a loop so every Prescript can be reached within 20–30 seconds of walking. Time runs from afternoon sun to golden hour, dusk, then night. Skies stay clear until P4, which turns dark and heavy; rain starts at P5 and lasts to the end. At night: sodium streetlights, neon signs in Korean and English.

| Area | Used in | Key props |
| --- | --- | --- |
| Back alley (start / end) | Intro, P6, ending A | Pipes, a puddle that reflects the cloaks, a shuttered door |
| Three-way intersection | P1 | Signpost, broken traffic light, a few idle NPCs |
| Hwan's bakery | P2, P5 | Counter, bread racks, a warm interior light that goes cold in P5 |
| Scrapyard | P3 | Car wrecks, a stray dog, a clock tower or bell visible above |
| Thumb street | P4 | Thumb banners (in its own style), a barricade, 3–4 soldiers |
| Hub edge / underpass | Ending B | Dark tunnel, the gold thread fades |

The player can't go back to closed areas: shutters and Index members block streets as the day goes on, which keeps the route tight.

## Characters and NPCs

All named characters are original, so the story doesn't conflict with canon. The names are placeholders.

| Character | Role | Notes | Model |
| --- | --- | --- | --- |
| Player Proselyte | Protagonist | Blindfold, hood, short cloak. No lines. | First-person arms only (saves a full body model) |
| Celine (Proxy) | Mentor, then pursuer | Cold and polite. Personal sword. Lines are short, like reading Prescripts aloud. | Full rig |
| Pip (Proselyte) | Familia friend, the P6 target | Talks too much for a Proselyte. Warm. Blindfolded. | Full rig |
| Familia ×3 | Background Proselytes | Silent, share one model with small changes | Shared rig |
| Hwan (baker) | P2 kindness, P5 victim | Older man, apron, nervous | Full rig |
| Messenger | Hands out slips | Seen only briefly, face in shadow | Reuse the Proxy base mesh |
| Thumb soldiers ×3–4 | P4 enemies | Uniform look, one shared model | Shared rig |
| Stray dog | P3 | Simple quadruped | Small rig |
| Backstreets citizens ×4–6 | Background | Idle loops, step aside from the player | Shared, low poly |

## Art, audio and UI direction

**Art.** Stylized anime characters (fits your Maya workflow) in a grimy, realistic-lit city. Index palette: black, white and gold. The world is desaturated blue-gray, and gold is used only for Prescripts (slips, the thread, cloak trim). Toon or soft-lit characters, PBR environment.

**Camera.** First person, so the player sees through the blindfold directly. Only the player's hands and sleeves show: cloak cuff, blade, slip. In one-sided encounters the view shakes and the blindfold edge slips into frame. For the final choice, movement locks and the view stays on Pip.

**Audio.**

- Afternoon street noise and a distant city hum, then rain from P5 onward. Music only at key beats (P5, P6, endings).
- Signature sound: a paper rustle every time a slip arrives, and a soft tear as it crumbles away.
- Muffled sound under the blindfold (low-pass filter). It opens up fully in ending A.
- Voice: none. All dialogue and slips are text, in Thai and English, switchable on the title screen and in the pause menu.

**UI.**

- Prescript slip (top right): cream paper, black serif text, a gold Index seal printed at the top, a deadline bar. No counter and no result.
- Interaction prompt in a single small font. No HUD otherwise: no health, map or minimap.
- End card: ending name, Grace score, playtime.

## Technical plan

Unity 6 with URP. It runs well on an RTX 4060 laptop, and URP post-processing handles the blindfold filter. Text uses the Unity Localization package (English + Thai string tables) and TextMeshPro with a Thai font such as Noto Sans Thai; test Thai vowel and tone-mark placement on Day 1, since it can render wrongly in TextMeshPro.

### Core architecture

- **`PrescriptData` (ScriptableObject):** id, slip text, type, deadline in seconds, a list of `Condition`s, success and fail events, Grace value.
- **`PrescriptManager`:** a state machine (Idle → Delivering → Active → Success / Fail) that walks an ordered list of six `PrescriptData`.
- **Conditions (one script each):** `EnterZone`, `GestureCount(n, zone)`, `InteractWith(target, count)`, `GiveItemToNth(n)`, `NoInput(seconds)`, `EndureHits(n, noAttack)`, `StrikeTarget`, `Choice(obey/refuse)`.
- **`BlindfoldVision`:** URP Volume (vignette, saturation, depth-of-field) + an audio low-pass filter. It blends to 0 in ending A.
- **`GoldThread`:** a LineRenderer or VFX Graph ribbon from the player to the active target.
- **Cutscenes:** Timeline + Cinemachine for the intro, P6 and both endings.
- **Player:** Starter Assets First Person Controller (input system) with an arms rig on the camera as the base.
- **Save:** none needed. Checkpoints in memory per Prescript.

### Art pipeline (Maya to Unity)

1. Model and retopo in Maya 2026, then UV and texture (Substance or hand painted).
2. Rig to a Humanoid-compatible skeleton so animations can be retargeted.
3. Export FBX (Y-up, cm scale, bake animations) and set the rig to Humanoid in Unity.
4. Animations: use Mixamo or Unity asset store packs for locomotion, and hand-animate only the signature moves (wave, pet, flinch, punish swing, blindfold removal).
5. Cloth: animate the cloak with Unity Cloth or bones driven by a spring script.

## Scope and milestones

Solo developer, deadline **December 20, 2026** (8 working days, Dec 13–20). The goal is a bug-free build that shows the idea and the gameplay, not a perfect one. Two hard rules: **no new features after Day 3**, and **only bug fixes on Day 8**.

Asset list: 3 hero character models (Celine, Pip, Hwan) plus first-person arms, 2 shared NPC models, 1 dog, 1 hub map, about 12 animations, 4 short cutscenes.

| Day | Date | Goal | Done when |
| --- | --- | --- | --- |
| 1 | Dec 13 | Unity project, first-person controller, graybox hub, slip UI | You can walk the whole hub and a test slip appears |
| 2 | Dec 14 | `PrescriptManager` + conditions | P1–P3 playable with boxes as stand-ins |
| 3 | Dec 15 | P4–P6, Tier 1–2 replacement slips for P2–P6, tearing at P4–P6, the choice, both endings, 3-fail hunt | **Feature lock:** a full run start to end on graybox |
| 4 | Dec 16 | Model Celine, Pip, Hwan (one shared base mesh) + arms in Maya | 3 characters textured |
| 5 | Dec 17 | Rig, Mixamo animations, import, shared NPC and Thumb models | Every character in game and animated |
| 6 | Dec 18 | Dress the hub, time-of-day lighting (4 setups), rain from P5, blindfold filter, gold thread | Final look in every area |
| 7 | Dec 19 | Audio, Timeline cutscenes, violence implication, end card | **Content lock**, then the first bug list |
| 8 | Dec 20 | Bug fixes only, Windows build, 3 test runs per ending, itch.io page | Uploaded with the disclaimer |

Full scope is kept: nothing is cut. The environment and the dog come from free asset packs to save time for characters and polish.

## Release and fan-work rules

Release on itch.io, **free**, with an unofficial-fan-game disclaimer on the page and in the game's title screen and credits.

**What Project Moon has said:**

- In its 2021 Q&A, Project Moon said it generally allows fanworks that aren't made for commercial purposes.
- The old Lobotomy Corporation secondary creation guide says not to use Project Moon's official image resources, so fan works aren't confused with official ones.
- Project Moon's Japanese guideline post is summarized as: keep fan works separate from the official works, don't claim their work as your own, and don't make money from their works as-is.
- In September 2025 Project Moon announced it would update the Fanwork Guidelines after cases of game client modifications, sharing resources without permission, private servers and AI training.

**Checklist for this game:**

- [ ] Set the itch.io price to free and turn off donations or pay-what-you-want (safest reading of "non-commercial").
- [ ] Use no ripped assets from Project Moon's games: no sprites, music, sound effects, voices, logos or UI. Make the Index emblem as your own symbol in the same spirit.
- [ ] Never call it official, and don't use Project Moon's logos in the title or cover.
- [ ] Read the **current** Project Moon Fanwork Guidelines (updated after September 2025) on Project Moon's official channels before upload. I could not read the full updated text.
- [ ] Check whether the current guidelines say anything about AI-generated assets. This matters if any model comes from Tripo or Hunyuan3D.

**Disclaimer (draft):**

> *Prescript* is an unofficial, non-commercial fan game set in the world of Project Moon's Lobotomy Corporation, Library of Ruina and Limbus Company. It is not made by, endorsed by or affiliated with Project Moon. The City, the Index and related concepts belong to Project Moon. The characters, story and assets in this game are original fan work.

## Open questions

Please answer these to finish the GDD.

All questions are answered.

- [x] Render pipeline: URP.
- [x] Ending B: outcome stays open.
- [x] Voice and language: text only, Thai and English.
- [x] Failure: no punishment, the next Prescript is replaced by fail-count tier, 3rd fail means you are hunted. Tearing at P4 = 2 fails, at P5 = hunted, at P6 = ending B.
- [x] Violence treatment: chosen per Prescript (see the success and failure tables).
- [x] Scope: full scope kept, free asset packs for the environment and the dog.
- [x] P6 target is Pip, the mirrored-slip twist stays, names Celine, Pip and Hwan kept.
- [x] Team and time: solo, deadline Dec 20, 2026.
- [x] Release: itch.io, free, with a fan-game disclaimer.
- [x] Camera: first person.

## Sources

- [The Index — Limbus Company Wiki](https://limbuscompany.wiki.gg/wiki/The_Index)
- [Backstreets — Limbus Company Wiki](https://limbuscompany.wiki.gg/wiki/Backstreets)
- [The City — Limbus Company Wiki](https://limbuscompany.wiki.gg/wiki/City)
- [Index Proxies — Library of Ruina Wiki](https://libraryofruina.wiki.gg/wiki/Index_Proxies)
- [Hubert — Library of Ruina Wiki](https://libraryofruina.wiki.gg/wiki/Hubert)
