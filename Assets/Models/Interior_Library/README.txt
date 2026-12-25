INTERIOR LIBRARY
309 low-poly models in 35 folders, made for Unity 6 URP. 1 unit = 1 meter.


INTO UNITY
1. Copy the whole Interior_Library folder into the Assets folder of your project.
   Keep the folders together: the models find their pictures in the Textures folder.
2. Wait for the import, then click  Tools > Interior Library > Set Up Materials.  Once is enough.
   - All models then share the materials in Interior_Library/Materials.
     Change "Walnut" there once and all walnut furniture follows.
   - Chrome, steel, brass and mirrors become metallic. Unity skips that when it reads FBX files.
3. Drag the models into your scene.


WHERE THE ORIGINS ARE
- Floor and table items: bottom center.
- Wall items (pictures, switches, curtains, wall cabinets, AC): on the wall.
- Ceiling items (lamps, cornices): on the ceiling.
- Moving parts: at their hinge or axis. Asset_List.csv says how each one moves.
- Fronts look along +Z, the blue arrow.


SIZES THAT FIT TOGETHER (in meters)
Interior doors   Hole 0.98 wide and 2.15 high, wall 0.15 thick. Origin = middle of the wall, on the floor.
Windows          Hole 2.40 x 1.825 (living), 1.50 x 1.425 (bedroom), 0.60 x 0.625 (bathroom), wall 0.20 thick.
                 Origin = middle of the wall, lower edge of the hole.
Curtains         Rod and curtains share one spot on the wall. Curtains stand on the floor, rods hang at 2.43.
Trims            Straight pieces are 1 m long. Stretch them a little along X to fill a wall.
                 Corners: skirting and wood trim 0.10, cornice 0.16, ceiling border 0.50 on each side.
Kitchen          Lower cabinets are open at the top, so that sinks can hang into them. A countertop closes them:
                 same spot, 0.86 higher. Sink: same spot, at 0.90. Faucet: at 0.90, 0.245 closer to the wall
                 than the sink. Wall cabinets at about 1.45, hood at 1.55.
Beds             Blanket: same spot as the bed, 0.27 higher. Pillows at 0.50.
Majlis           The pattern repeats every 0.5, so 1 m and 2 m seats join cleanly. Cushions sit at 0.22.
                 The corner seat is made for the back right corner of a room. Set Y to -90 for the back left one.
Bathroom         Faucet: on the sink cabinet at 0.86, its middle 0.055 from the wall.
                 Towel: same spot as the towel rack, 0.53 lower.
Small things     The dates lie in their bowl at 0.045, the wooden tile in its socket at 0.012.
                 Puzzle parts on the metal panel: 0.02 in front of the wall.


GOOD TO KNOW
- Every lamp uses the material Light_Emission. It glows but gives no light, so add your own lights.
- Pictures, screens, photos and papers have their own materials (Picture_Large, TV_Screen, Photo_Surface,
  Letter_Paper ...). Put your clues there.
- Mirrors need a Reflection Probe near them.
- For baked light, switch on "Generate Lightmap UVs" in the import settings of the models.
- Clock hands and dials turn around Z. Plus is clockwise when you look at the front.
- The number wheels of the combination lock show their number at X = number x 36 degrees.
