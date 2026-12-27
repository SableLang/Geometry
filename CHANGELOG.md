# Changelog

Where the port gives a different answer from the frozen C# Vixen on the
same input, by decision. A Vixen bug fixed in passing is written beside its
comparison, in the code and the tests; this lists the behavior changes a
user of Vixen's output would notice.

## Unreleased

### `Geometry`: normals, verbs and booleans

- **A boolean's corners are welded by distance** (#105), within 1e-5 or 1e-6 of
  the largest coordinate, and worked out in F64: Vixen's grid left cracks in one
  turned cut in eight, and in nearly all of them 100 m from the origin.
  A slit the weld itself opens is filled, so two closed solids give one with no
  open edge a kilometer out too.
- **A boolean cuts only the faces in the other solid's reach** (#395), and gives
  the rest back whole. A small box out of a sphere of 8,192 faces takes 32 ms
  where Vixen's way took 1.6 s.
- **`MeshOperations.stitch` takes time in proportion to the faces** (#397), and
  `knife`, `planeCut` and the booleans with it: 65,536 faces in 37 ms, not 3.5 s.
- **A cut pipe is capped with a ring** (#178) of convex faces, where Vixen also
  covered the bore, and the next boolean took it for solid.
- **A plane cut far from the origin is on its plane** (#177): at 10 km Vixen's
  was 20 cm off, and a plane 10^9 m out stopped a development build.
- **Slopes flush with each other are one surface to a boolean** (#175),
  whichever way their normals round.
- **A boolean of a turned operand has the right volume** (#98). Vixen lost some
  of it for two thirds of the pairs of boxes, and could swallow one that was
  meters away.
- **A tilted plane cut is closed** (#99): the two faces of an edge now make one
  position where the plane crosses it, and about one cut in fifty had a gap.
- **`EditMesh.triangulate` leaves a face's holes open** (#84): one loop that
  runs to a hole and back along an edge was fanned across it.
- **A mesh placed by a transform that mirrors faces outward still** (#97), in
  `MeshOperations.append` and as an operand of `MeshBoolean`; Vixen left it
  inside out, and a boolean took it for the space around it.
- **A corner that is not finite no longer stops the tangents' weld** (#187): it
  is left out of it, where nearly every tangent of the mesh changed.
- **A capsule lower than it is wide is a flattened ball** (#179) within its
  size; Vixen's rose to its width and folded into itself.
- **An extrude moves each part of its region along its own normal** (#154):
  the top and the bottom of a box both go out. Vixen moved both along the sum
  of their normals, which was +y or rounding noise where they cancel; a part
  whose own normals cancel is now left as it is.
- **An inset moves the rim's edges in by the amount** (#155), so the border is
  that wide on every side, at a concave corner and round a hole. Vixen moved
  each corner by the amount towards the middle of the region. An amount too
  large stops where the first edge is nothing: a rectangle ends as a line.
- **A dissolve takes out what would be a line walked out and back** (#152),
  and **a knife's cut that runs outside its face is refused** (#156).
- `MeshSurfaces.autoSmooth(angle:)` and `defaultSmoothingAngle` are in degrees,
  as every setting's angle is; Vixen's are in radians.
- **A face's normal and area do not depend on where the mesh is** (#86).
  Vixen's lose their digits away from the origin, so a flat wall of 1 cm
  faces a kilometer out fell into hundreds of groups. A face some 1e20
  across has a normal, and one with a corner that is not finite has a zero
  normal and not NaN (#93).
- **`autoSmooth` never joins two faces that meet at the angle itself**
  (#181): a cylinder of twelve sides is hard all round at the default, where
  Vixen made four patches. An angle of zero joins nothing.
- **`weld` and `mergeByDistance` take out a line walked out and back**
  (#165): a quad with two opposite corners joined goes.
- **`loopCut` with no quad beside the edge does nothing** (#167); Vixen
  added positions to the faces and gave an empty list.
- **Groups stay apart** when a mesh with negative groups is appended or
  combined, and a new group never overflows (#169).
- **A boolean operand whose faces are all flat or not finite is empty**
  (#176): Vixen gave the other operand, or it inside out.

### `Geometry`: the simplifier

- **An open mesh is not pinched to a point** (#189), and the last triangle
  of a separate piece stays (#188); Vixen removed the piece at an error of 0.
- **The unit does not matter** (#198), and a position that is not finite
  spoils only its own triangles (#190).
- **It takes positions and corners alone** (#191), locks the border unless
  told not to, and can stop at an error (#200).

### `Geometry.Clusters`

- **A flat part is simplified evenly** (#69), the shorter edge first where
  collapses cost the same. Vixen took the lower vertex, so one ate the rest of a
  sheet: of 48 by 48 cells simplified to a tenth, 177 triangles met at a position
  where 14 do now. A grid of 100,000 triangles takes 0.17 s, not 2.7. Stored
  clusters change with it.
- **Clusters and groups are in one piece** (#100), and their borders a third as
  long, so every level is half the one below. A sphere of 327,680 triangles ends
  at one root in 13 levels, where Vixen kept 49,932 triangles in its fallback and
  stored the mesh seven times over.
- **A group that loses less than 15% of its triangles is not made a level**
  (`leastReduction`, #218): its clusters are roots. Vixen stored a mesh that
  barely simplifies ten times over. A `simplifyRatio` above 0.85 needs a smaller
  `leastReduction`.
- **Many triangles on one edge no longer stall the cluster build** (#104): it
  takes time in proportion to them, and not their cube.

### `Geometry.Navigation`

- **The last strip of a level is kept** (#47, #50). A tile whose floor is no
  more than two columns wide was empty by the watershed: a 20 m floor in tiles
  of 64 cells lost a strip along two of its sides.
- **Tiles stay joined at their borders** (#408). An outline could be simplified
  off the border, and its edge was then joined to nothing: of a 40 m floor with
  16 pillars in tiles of 32 cells, Vixen's agent reached 22 places in 369.
- **An area too small for a region of its own keeps its cost** (#4): it was
  merged into the ground around it, and its cost lost.
- **A tile rebuilt around an obstacle is the tile a bake would give** (#4).
  Under the watershed Vixen went on with the distances from before the first.
- **Polygons agree in height along the edge they share** (#49): one ran out of
  detail vertices where its neighbor had not.
- **Off-mesh connections that belong to no tile are counted** (#4), in
  `NavMeshBakeResult.droppedConnections`.

### `Geometry.Remeshing`: the conditioning

- **Small and thin triangles no longer leave holes** (#257): their short edge is
  joined, or the face on their long one split, and `ConditioningReport.slivers`
  counts them. Vixen dropped them, which opened a closed mesh of fine detail.
- **Holes are filled without folds** (#259): a concave hole by ear clipping, a
  hole of three corners by one triangle, and a T-junction by splitting the face
  on its long edge. Vixen's fan round the middle gave overlapping triangles and
  triangles without area.
- **A shrinkwrap is closed and manifold** (#415), whatever it wraps: a grid cell
  has a vertex for each sheet through it, where Vixen's one glued the two sides of a
  thin wall together and the repair then cut them open. Of seven solids at three
  sizes ten came out open. Its grid is half a cell off the box, so that a wall along
  the axes is not on the samples.
- **The shrinkwrap follows the surface** (#260): its vertices are where the
  grid meets the surface, not near the middle of the grid's edges, so that a
  flat wall stays flat and a finer grid is smoother. Vixen's leans by about
  twelve degrees at any size.
- **A vertex of a thin wall stays on its side** (#262): the pre-remesh projects
  onto the surface that faces the way it does, not onto the nearest of both.
- **A small tetrahedron stays one** (#258), where Vixen's pre-remesh left one
  triangle twice, back to back.
- **A closed component comes out facing outward, and an open one as most of its
  area did** (#128). Vixen turned each to agree with its first face, so a mesh
  whose face 0 was backwards was turned inside out, and one inside out stayed
  so. A cavity stays a cavity.
- **The pre-remesh keeps corners and sharp edges** (#129), where Vixen's cut
  a plain box down to half its volume. `ConditioningSettings.keepCreases`
  off is Vixen's.
- **It leaves no triangle folded back on its neighbor** (#263), as Vixen's
  did along the rims of cylinders and cones.
- **It projects through a triangle tree** (#130, #267), not a grid: a mesh
  dense in one place, or of long slanted triangles, takes neither the time nor
  the memory it did, and a mesh of any scale is projected onto. Where two
  points of the surface are as near, it may be the other one, and what the
  remesher makes from there on differs in its details.

### `Geometry.Remeshing`: the features

- **A crease, a seam and a guide are one line of edges at any quad count**
  (#163): the path over the mesh nearest to them. Vixen's take every edge within
  a hundredth of the size, and lose all of them at the default budget.

### `Geometry.Remeshing`: the fields

- **A corner where creases meet turns nothing round it** (#412) and is no
  singularity. Its averaged plane pulled the flat faces of a box up to 11° off
  their edges, and at some budgets cut it into 20 patches, not 6.
- **A long thin shape has a direction everywhere** (#318). Vixen lost most of
  the field of a bar 128 long and 1 thick whose edges are smooth.
- **Where features meet, the one that runs straight through sets the direction**
  (#317), and a guide never turns a crease it ends on. Vixen took whichever was
  listed first.
- **The edges of a small square hole stay** (#414), and of a slot or a post, for
  leading to each other; Vixen's quads run straight across its rim. A voxel
  surface keeps a few lines more.
- **Short features that were asked for stay** (#316): the rim of a small hole, a
  crease, a group, a seam, a guide; and so do the short edges at the ends of a
  long box. Vixen pruned whatever was shorter than 15% of the diagonal.
- **A feature's direction at a sharp corner is one of its two sides** (#315).
  Vixen's was the diagonal between them, 45° off both, and every flat square got
  four singularities.
- **A principal direction is not taken from rounding** (#326): on a fine tube
  Vixen's were up to 41° off, and one corner of a box had noise for one.

### `Geometry.Remeshing`: the remesher

- **`RemeshSettings.targetQuads` is met** (#413), within a few percent wherever
  the patches can be filled with so few. Vixen's output was up to 1.6 times over
  it, and only warned. `Remesher.runawayMultiple` and its warnings are gone.
- **`RemeshDump` shows what the remesher does**, with a density mask on the
  source and the counts scaled to the budget.
- **`RemeshSettings.symmetry`** (#43) remeshes the half behind a plane and
  reflects it. Unlike Vixen's: the whole has the quads asked for and not twice as
  many; a density mask and guides in front of the plane count; a solid that ends at
  the plane has no wall inside; a shrinkwrap is of the whole; and the report is of
  the whole mesh and does not call the half's opening a defect.
- **`RemeshSettings.generatesUvs`** (#43), on by default as Vixen's, gives the output
  an atlas of its own (`AtlasSettings`). Its time and how many charts it has are a
  stage of the report, `RemeshStage.Atlas`, and not part of `Transfer`.
- **`Remesher` refuses a layout that covers less than nine tenths of the
  surface** (#295), where Vixen filled what patches there were.
- Colors or weights of another number than the mesh's are refused before the
  remesh and not after it, and without attributes `Remesher.remesh` never throws.

### `Geometry.Remeshing`: the layout

- **The corners of low steps stay sharp** (#381): a short crease between two others
  was taken for noise before the layout, and flipped. Stairs, a plate with a hole and
  a union of two boxes now come out on their surface to rounding at every budget.
- **A patch's corners are put where it is square** (#381), and never where it bends
  inwards, and a patch much longer than wide is cut across; where that leaves a hole
  or a folded quad, the remesh is made with Vixen's choices too, and the best is
  given. Of 192 remeshes 21 have a folded quad, not 73 (with the two changes beside
  this one). A quad can be a little further off the surface for it: 1.2% of the
  diagonal on a sphere of 200 quads, where Vixen's was 1.0%.
- **A patch is filled through the map of its own triangles wherever there is one**
  (#381). Vixen gave the map up for a rounding error, or for a blend of the sides that
  folded less, and a blend can lie outside its patch. The map of a large rough patch,
  whose sweeps grew without end, is now solved.
- **A remesh uses every thread unless told otherwise**, as its documentation said
  (#38): the cross field was solved on one when no `degree` was given, and the
  shrinkwrap took all whatever was. The solve on every core now gains from them, 75 ms
  for 50,000 vertices instead of 275.
- **A mirrored remesh has no positions that nothing uses**: those of a quad flat in
  the plane, which is left out, were kept.

### `Geometry.Remeshing`: the quad counts

- **A patch that cannot be given quads leaves a hole of its own only** (#400): with
  one such, Vixen left out every patch that had come to nothing. A flight of 48 steps
  in 100 quads has one patch missing, not 104, and 797 quads.
- **A part of the surface that cannot be laid out no longer takes seconds** (#396):
  it is given up once, and the parts that share no side are solved each alone.
- **A patch with very uneven sides is laid out** (#379), where Vixen refused 10
  quads against 340. One too uneven for the steps allowed says that, not that the
  layout has no solution.
- **The counts are as close to the density asked for as they can be** (#378), but
  for a rare layout. Vixen's search missed that in one of thirteen small layouts and
  on nearly every test shape, and let feature edges collapse in layouts that
  could keep them. It takes milliseconds longer.

### `Geometry.Remeshing`: the extraction

- **Folded quads are unfolded** (#381): after the relaxation, positions round a
  quad that is folded or lies upside down are moved to where its corners are open.
  Of the seven fixtures' the sphere's go from 21 to 5 and the cylinder's from 32 to
  10, most of which `minScaledJacobian` does not show, as it goes by a quad's own side.
- **Fewer folded quads** (#377, #405, #315, #316): a patch with a corner merged by
  a side that came to no quad is laid out like any other, where Vixen fell back to
  a blend that folds. With the features and the layout below, six test shapes with creases at eight
  budgets went from 1133 folded quads to 205.
- **No quad has a corner twice** (#376): a patch round a slit that would give one is
  left out, with the warning Vixen has for the others.
- **An open mesh keeps its border with `freezeBorder` off** (#375): the rim's quads
  slide along it. In Vixen the mesh shrank from it, a square to 27% of its area.

### `Geometry.Remeshing`: the patch layout

- **A torus is not refused** (#400): where every walk that is to cut it meets
  only itself, it is cut along one of those, the two sides of a single cut are
  joined, and a patch that goes all the way round is halved. Of 192 remeshes of
  simple solids 6 were refused and 5 had a hole; 2 have one now.
- **Fewer holes where patches came to no quads** (#400): the sides of the
  patches are grouped so that every arc can have a quad where there is such a
  grouping, and arcs that would join two corners of a patch get one. Two boxes
  joined into one had 38 open edges, and have none.
- **A surface with a handle and an opening is laid out whole** (#161): a patch
  with a handle on it is cut open through it. Vixen took it for a square, and
  made three quads of a torus with a hole in it, without a warning.
- **A patch border goes on from the corner of a hole** (#405), and from every
  corner of features three right angles wide on one side. Vixen's started at the
  field's singularities only, and the patch beside such a corner folded.
- **A tube and a torus are laid out whole** (#292, #294): Vixen dropped a
  patch that met itself along a cut, and a component whose only cuts
  divided nothing, and gave no mesh, or two quads.
- **A layout that covers less than nine tenths of the surface is not
  usable** (#295), and says how much it covers; Vixen's was usable with one
  patch.
- **A patch of more than about 2,000 triangles is laid out to its middle**
  (#382): Vixen solved every patch with the same few sweeps, which left the
  quads of a large one crowded there.
- **A ring is opened along its own edges** (#291), and not through a band one
  edge wide beside it.

### `Geometry.Uv`

- **`UvDensity.weighted`, given materials, is Vixen's `Override`** (#27), a
  keyword here; and `UvStacking` offers no pair with a coordinate that is no
  number, where Vixen took the two for the same.
- **The eleventh UDIM tile starts the next row** (#6), and there may be a
  hundred: Vixen went on along u to 64, where a tile past the tenth has no
  number. `UvPlacement.apply` and `UvTiles.of` agree on which way rows go.
- **An island whose box is no number is packed as one texel** (#26), and the
  others as they would be without it.
- **An island names its chart and the report lists the charts without one**
  (#225): `UvIsland.chart`, `UvReport.refused`, with `ChartRefused` and
  `ChartRefusal` public. Before, only the warnings' sentences said it.
- **A chart that lies over itself is refused, and the charter cuts it** (#133):
  a spiral ramp of two turns has no fold, and Vixen called it injective.
- **A vertex that only triangles without area touch is placed on its edge**
  (#268), or between its neighbors; Vixen put it at the origin, over the chart.
- **A sliver no longer folds the chart it is on** (#271): the
  weights of a triangle no longer depend on the shape of another.
- **A chart that only ARAP folds keeps its conformal layout** (#270), with a
  warning, where it was refused.
- **A flat chart is laid out flat whatever its size** (#134): LSCM's equations
  are factored and solved, where Vixen iterates a thousand times and refuses a
  flat strip of 1,000 quads as folded.
- **ARAP factors its matrix once** (#272) in place of 64 conjugate-gradient
  solves: a flattening takes a third of the time and no longer matches Vixen's
  to the last bit.
- **A vertex that only triangles without area touch is no pin** (#269): a flat
  strip with such triangles on its end came back distorted.
- **Charts are merged until no two adjacent ones pass together** (#106). Vixen
  tried a pair that had failed again and again, and stopped at the first round
  with no merge, so a torus kept two to three times the charts it needs.
- **A card with a front and a back over the same positions is charted** (#220);
  Vixen could not tell the two apart and gave it no island.
- **A chart whose parts meet only at a point inside it is refused** (#221), as
  a bowtie is; Vixen laid two cones on one tip over each other.

### `Geometry.Baking`: the attribute transfer (#34)

`AttributeTransfer.transfer` gives Vixen's answers on Vixen's own fixtures
(groups and smoothing exactly, the rest within 1e-5 or 1e-6;
`AttributeTransferTests`), but that the smoothing groups are numbered from 1
(#116): Vixen's first was 0, which means that every edge is hard. A face also
takes nothing from a side of the source that faces away from it while one
that faces its way is about as near (#120), and a concave face votes with its
own area only (#122). On broken input it differs in two ways:

- **A target position that is not finite is not asked about.** Its corner
  queries and its weight query miss, so its corners keep zero normals and
  it is counted unbound; Vixen asked its tree about the NaN point and took
  whatever came back.
- **A source weight that is not positive is skipped, NaN included**, in
  the transfer and in the mirror (`AttributeMirror.reflect`). Vixen skipped
  only weights of zero or less, so a NaN weight was blended into every
  vertex near it, and in the mirror its bone was looked up in the bone map
  unchecked.

### `Geometry.Baking`: the map bake

- **A mesh far from the origin bakes as it does at the origin** (#359): the
  bake is made about the source's middle. Past a few thousand of its own
  sizes out most rays started on the surface and missed.
- **The bent normal leans the same at every supersampling** (#109): the open
  directions are summed over all of a texel's rays. Vixen made each sample's
  few unit first, and beside a wall a map leaned 19 degrees with four samples
  a texel where it leaned 32 with one.
- **With a cage, the skew leans from the cage's line** (#237): Vixen leaned
  from the smoothed normal, so a skew of nearly nothing, or one a skew map
  masked out, already turned every ray off that line.
- **A corner that is not finite spoils no other face's curvature** (#248), and
  one too far off the atlas claims no texel it does not touch (#250).
- **A chart claims the texels it is inside of, not those it only touches**
  (#244): two charts that meet on a line of texels keep their own, and one in
  the next tile takes no column of this one. A chart with no area has what it
  touches and no other is inside.
- **A rounded edge does not darken the occlusion** (#232): it is measured on
  the surface as it stands, and the bent normal is turned with the normal.
- **A bake's distances are shares of the box its source's triangles fill**
  (#233), not of every position's, so a stray position changes nothing. A
  triangle with a corner that is not finite, or beyond `1e18`, is left out with
  a warning; in Vixen one made every ray miss.
- **The curvature of the normal map is over the texel's own lengths** (#234).
  Vixen used one length for the whole target, wrong on an atlas that is not
  square and wherever a chart was off the atlas or shared its place.
- **A texel on an edge is sampled from the lowest triangle that holds it**
  (#249). Vixen asked only the texel's lowest and highest: where two charts
  share a place in the atlas the diagonals of the one read the other, and
  round a vertex the sample was clamped to an edge it is not on. At 32 × 32 a
  baked sphere's normals change in some 40% of the texels, by up to an eighth.
- **The bake splits a face as `EditMesh.triangulate` does** (#245), a convex
  quad across its second and last corners. Vixen fanned every face from its
  first corner, so a concave one claimed texels outside itself, and its
  tangents were not those of the triangles a renderer is given.
- **An island goes across an edge whose positions are doubled** (#246), as a
  file splits them at a hard edge, where the coordinates agree; Vixen's
  islands, borders and bounds maps showed a seam there.
- **A wall further than the occlusion's radius is as thick as the thickness
  map goes** (#231). Vixen read it as no wall, so a part thicker than the
  radius baked as an open sheet and a cube thinner than half of it.
- **An edge rounds and marks its own surface only** (#235): a parallel one
  within the width above or below it, a floor under a box, is left flat.

### `Geometry.Baking`: the 8-bit encoding (#30)

`MeshMapEncoding.encode` is the editor's `MeshMapBake.Encode` without its
PNGs, and the same bytes where the two overlap (`MeshMapEncodingTests`,
against Vixen's own bakes). It is the quantization of every plane
`MeshMapPlanes.of` gives, which changes three things:

- **A wide bake is encoded at its own shape.** Vixen's images were
  `Resolution` square whatever the bake's height, and a 512 × 256 bake
  wrote a 512 × 512 image whose lower half was opaque black.
- **The ids are colored as the planes color them**, by the bake's
  palette or as the packed colors they are. Vixen's took every id's
  golden-ratio hue (`IdColour`) whatever `IdPalette` and `IdsAreColours`
  said. An island is colored by its number, always from the random
  palette.
- **Every map is encoded**: the color (red, green and blue), the opacity,
  the edges, the islands, the borders, the bounds and the density as well. Vixen's
  encoding predated them and wrote none, although its bake produced them.

The rest is kept: the top row first, a direction stored about a half, a
measurement with no range written as a flat half with a scale of zero, and
every byte rounded half to even.
