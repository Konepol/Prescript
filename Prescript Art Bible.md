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

- Cel shading frame-wide: characters, buildings, props and ground all use the same toon ramp (2 to 3 bands) and the same thin dark outline. Nothing is left on the default lit look.
- Blindfold view: mostly clear but muted. Colours wash toward gray-blue, the edges darken, far things blur, and sound is muffled. Gold stays bright through the filter. In ending A the filter blends away.

## World

- **Low-poly, built in Unity by Claude to match the characters.** Free realistic PBR asset packs are not used.
- **Cramped and cluttered:** narrow streets, stacked buildings, overhanging signs and cables, pipes, crates, laundry lines, puddles.

## People

- **Low-poly, built in Unity by Claude** (the developer can swap any one for a Maya model later). Stylized adult proportions, about 6 heads tall, with a slightly big head and hands.
- **Faces:** separate eye and mouth images that float just in front of the head (like Roblox face decals). They swap per mood (neutral, smile, scared, eyes closed, and so on) and blink.
- **Proselytes** (player, Pip, the familia): no hood. A short white cloak to the elbows with a stand-up collar up to the chin, a gold collar edge and a gold brooch, over black formal clothes, and a black blindfold with gold trim (canon). The cloak hangs on bones and swings with movement.
- **Celine (Proxy):** a long white coat with more gold, no hood, a longsword at the hip, also with no blindfold, since promotion removes it (canon). Tall and clearly in charge.
- **Hwan, locals, Thumb soldiers, the dog:** the same low-poly style. The soldiers share one uniform look.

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
