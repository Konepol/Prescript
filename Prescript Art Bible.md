# Prescript — Art Bible

Decided with the developer on Dec 13, 2026. Where this file disagrees with the GDD's "Art, audio and UI direction" section, this file wins.

## Style statement

Cel-shaded low-poly Backstreets: chunky shapes, two-band toon light and thin ink outlines, a cramped and cluttered city in wet blue-gray concrete, with gold kept only for the Index.

Reference for mood (not to copy): the Backstreets scenes of Library of Ruina. Use no Project Moon images, models or UI.

## Palette

All colours come from `Palette.cs`. No default materials and no literal colours anywhere else.

| Role | Hex | Name |
| --- | --- | --- |
| Ground | `#22262D` | Asphalt |
| Walls | `#4A505A` | Concrete |
| Props | `#5A4636` | Rust |
| Index white | `#E4E2DB` | CloakWhite |
| Index black | `#16171B` | FormalBlack |
| Shadow | `#0E1116` | Shadow (kept blue-black, never pure black) |
| Night light | sodium orange | Sodium |
| Accent | `#D9A441` | Gold, only for slips, the thread, cloak trim, the seal |
| Paper | `#EFE6CF` | Paper |

## Light story (the GDD's four setups)

1. **Afternoon (intro to P2):** a low, warm-white sun, cool blue-gray shadow, light haze.
2. **Golden hour (P3):** long orange light, warm fog.
3. **Dusk (P4):** heavy clouds, violet-gray, the street lamps come on.
4. **Night (P5 to the end):** sodium streetlights, neon signs in Korean and English, rain and wet reflections.

Weather follows results: rain starts at P5 on a run with no voids, and each void brings it sooner and heavier.

## Shading

- Halftone cel shading frame-wide, from the developer's own ToonShade shader (Halftone mode): a crisp two-tone light from the sun over the hand-painted textures, with print dots in the shadow that grow as it deepens, in a darker shade of each surface's own colour. Characters also get a swelling ink hull outline; buildings and props use the screen outline. Only the wet ground (asphalt, sidewalks, puddles) keeps the plain toon shader, so the rain can make it shine.
- Blindfold view: mostly clear but muted. Colours wash toward gray-blue, the edges darken, far things blur, and sound is muffled. Gold stays bright through the filter. In ending A the filter blends away.

## World

- **Low-poly, built in Unity by Claude to match the characters.** Free realistic PBR asset packs are not used.
- **Cramped and cluttered:** narrow streets, stacked buildings, overhanging signs and cables, pipes, crates, laundry lines, puddles.
- **Facades** (the approved sample building): plinth, ledges at every floor, framed windows with sills and lintels (mostly dark, some warm, the odd teal TV), shopfronts with ribbed roller shutters and coloured awnings, AC units, balconies with laundry, drainpipes, cables, hanging neon signs, rusty roof tanks. Each street face is one merged mesh.
- **Props** are faceted: no smooth cylinders or spheres anywhere; eight-sided shapes instead.

## People

- **Low-poly, built in Unity by Claude** (the developer can swap any one for a Maya model later). Stylized adult proportions, about 6 heads tall, with a slightly big head and hands.
- **One model each:** body, clothes, hair and cloak are merged into a single skinned mesh; only swords and the face images stay separate. Parts must not poke through each other.
- **Faces:** separate eye and mouth images that float just in front of the head (like Roblox face decals). Moods: neutral, smile, scared, sad, eyes closed, stern, worried; they blink. Faces follow the story: cowering is scared, kneeling sad, a sale or a bow ends in a smile, staring locals look worried, the Thumb glare, Pip smiles until P6, Hwan worries from the dusk warning on, Celine turns stern when she draws.
- **Proselytes** (player, Pip, the familia): no hood. A short white cloak to the elbows with a stand-up collar up to the chin, a gold collar edge and a gold brooch, over black formal clothes, and a black blindfold with gold trim (canon). The cloak hangs on bones and swings with movement.
- **Celine (Proxy):** a black three-piece suit and black gloves under a floor-length white cape, open at the front, with a gold collar and fasteners; no hood, a longsword at the hip, and no blindfold, since promotion removes it (canon). Silver-grey hair in a low ponytail. Tall and clearly in charge.
- **Hwan, locals, Thumb soldiers, the dog:** the same low-poly style. Hwan wears an apron, rolled sleeves and a pale cap; locals have collars and varied hair; the old woman a shawl and headscarf; the Thumb's soldiers a crimson knee-length overcoat edged and cuffed in gold over a black band-collar shirt, a crimson fedora, a gold rank badge and a bayonet rifle; their Capo the same coat to the ankle with gold-striped cuffs and no hat.
- **Walking:** legs swing from the hips and arms against them; wider at a run.

## Player view

- First person. Only the hands and sleeves show: the white cuff with its gold trim, the slip, and the sword.
- **Sword:** a longsword (long straight blade, cross guard, two-hand grip, wheel pommel), sheathed at rest. Holding attack draws it and readies the strike. Letting go sheathes it again.

## Dialogue and camera

- No voice. Lines show as bottom subtitles: the speaker's name and the line, small and plain, fading out. Thai and English.
- On story lines (Celine's orders, Pip, Hwan begging), the view turns toward the speaker over about 0.5 s, holds while the line shows, then gives control back. It doesn't turn for background chatter.

## UI

- **Title screen:** a single Prescript slip on black, the title on it in serif, a paper rustle.
- **The slip:** cream paper, black serif text, a gold Index seal, a deadline bar. It opens in the middle of the screen, then moves to the top right. Tab or a click brings it back to the middle. It never shows a count or a result.
- **Fonts:** free fonts with Thai support (the Noto family), serif for slips and sans for subtitles and prompts.
- **Gold thread:** hidden by default. It appears only when the player is lost (no progress toward the current area for a while, or wandering away from it), and it leads to the *area* only (the bakery, the scrapyard), never to the exact target or answer. It fades once the player is in the area.

## Audio

- Street noise and a city hum by day, rain from P5 or the first void.
- **Music:** only a low ambient drone at the key beats (P5, P6, the endings), with no melody.
- Signature sounds: a paper rustle when a slip arrives, and a soft tear when it crumbles away.
