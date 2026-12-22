# S2: living things, early humans, the Sun and the planets, cut from facets

From track 1, 22 December 2026 · for track 2 · done. Common rules: [S-common.md](S-common.md), [../forms.md](../forms.md).

**What exactly.**
1. *Living things* (`Life/LifeFigures.cs`, `LifeFiguresLayer.cs`, `life_figures.json`: 22 kinds, today flat outlines filled with grains). Write `Tools/life/figures3d.py` that sculpts each as a small closed body and writes `Assets/Resources/Data/life_figures3d.json` (corners, triangles, which edges turn, an eye). Sculpt by hand in code: a body is a loft of 5 to 8 sided rings along a spine; legs, fins, tails, horns are tapered prisms; wings are folded plates; petals and leaves are bent shards; the ammonite is a spiral of cut segments. Proportions from the outlines that are there and from what the animal really looks like. No model from elsewhere. 80 to 250 facets each. Exaggerate what makes it that animal (the head and short arms of the tyrannosaur, the sail of the wing, the hump of the back). They stand three-quarter to the viewer, so that depth shows, and turn a little (a few degrees, slowly), a wing beats, a tail sways.
   Lit edges: the outline and the ridges only.
2. *The pyramid of eaters* ("Hunters, Plant eaters, Plants"): the same three layers as cut, stepped slabs of facets.
3. *Early humans* (`Peoples/HomininBody.cs`, `HomininFigure.cs`): the lofts stay (they carry each species' true proportions and the gait), but with 7 or 8 sides and fewer rings, flat facets without the cloud of points, the outline lit, the ridge of brow, spine and shin lit softly. The brain at its true volume stays, as a cut stone of about 40 facets inside the head. Hand axe and hearth: cut stones, a flame of three or four shards.
4. *Sun, Earth, Moon, Theia* (`Matter/MatterBodiesLayer.cs`): cut spheres of 320 facets (from an icosahedron; 1,280 where they stand larger than 100 pixels). The Earth: land and sea in two tones, the coast following the facets; the young Earth with glowing cracks between some facets. The Sun: hot facets that change tone slowly, like boiling, and a few shards that lift off. Web, galaxy and nebula: keep their shape and points, but draw the points as small shards that lie in the plane, arms as rows of facets, larger and fewer; no smooth glow disc.
5. Colours: matter red, life green, human blue, exactly as today.

**Yours:** `Assets/Scripts/Life/LifeFigures*.cs`, `Assets/Scripts/Peoples/Hominin*.cs`, `Matter/MatterBodiesLayer.cs`, new shaders `WhyFigure*.shader`, `Tools/life/`, the new data file.
**Pictures:** views `life`, `hominins`, `earth`, `stars`, `cosmos`, `overview`, `prehistory`; crops of each animal at 600 pixels (find a camera, or take 4K pictures `@3840x2160` and crop).
**Good enough:** shown only the shape, a stranger names 18 of the 22, and calls them one family.

## Answer

Done on 22 December 2026 (`89b0439`, `72de8b2`, `f9ba4de`, `d0cdc69`). 22 living things, the early humans with brain, axe and hearth, Sun, planets, galaxy, cloud and web are cut from facets.
Thin: several bodies have more than 250 facets; bacterium and first cell say little by themselves; a dark disc lies under the galaxies; the strike that made the Moon was not filmed.
