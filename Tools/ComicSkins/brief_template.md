Use the image generation tool to EDIT image 1.

Image 1 is one panel of a painted 3D-cartoon comic for a mobile game ({WIDTH}x{HEIGHT} px).
Images 2 and 3 are plain 3D renders of the hero's NEW outfit (turnaround and upper-body close-up). They only show the outfit and colors: draw it in the comic's painted style, not in the flat render style.
Any further image is an already approved edited panel: match its rendering of the new outfit.

WHO TO CHANGE: only the hero.
{BASE_DESCRIPTION}

NEW LOOK FOR THE HERO:
{SKIN_DESCRIPTION}

KEEP EVERYTHING ELSE IDENTICAL TO IMAGE 1:
- Same framing, camera, composition, background, lighting and colors, pixel-close to image 1.
- The hero keeps exactly the same pose, gesture, hand and finger positions, size, position, head angle and every prop he holds or touches (axe, mallet, skull, rock, stick, rope...).
- All other characters stay untouched: crewmates with yellow or teal bandanas, the trader (coral headband ring, brick-red vest, green ragged shorts, barefoot), skeletons and the skeleton boss.
- Characters in this comic have NO facial features: the hero's face stays a smooth blank face, no eyes, no mouth.
- No text, no speech bubbles, no frame, no border.

Output exactly {WIDTH}x{HEIGHT} px. Save the edited image as `{OUTPUT}` inside this workspace (copy it from the generated images folder). Open the saved file and check it: if the hero still wears the old outfit, if his pose changed, or if anything else changed noticeably, generate again (at most 3 attempts).

Finally reply with ONE line of JSON and nothing else:
{"file": "{OUTPUT}", "hero_bbox": [x0, y0, x1, y1]}
where hero_bbox is the hero's bounding box in pixels of the saved image, including hair, headwear and held props.
