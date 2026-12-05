# Changelog

Where the port gives a different answer from the frozen C# Vixen on the
same input, by decision. A Vixen bug fixed in passing is written beside its
comparison, in the code and the tests; this lists the behaviour changes a
user of Vixen's output would notice.

## Unreleased

### `Geometry.Baking`: the attribute transfer (#34)

`AttributeTransfer.transfer` gives Vixen's answers on Vixen's own fixtures
(groups and smoothing exactly, the rest within 1e-5 or 1e-6;
`AttributeTransferTests`). On broken input it differs in two ways:

- **A target position that is not finite is not asked about.** Its corner
  queries and its weight query miss, so its corners keep zero normals and
  it is counted unbound; Vixen asked its tree about the NaN point and took
  whatever came back.
- **A source weight that is not positive is skipped, NaN included**, in
  the transfer and in the mirror (`AttributeMirror.reflect`). Vixen skipped
  only weights of zero or less, so a NaN weight was blended into every
  vertex near it, and in the mirror its bone was looked up in the bone map
  unchecked.

### `Geometry.Baking`: the 8-bit encoding (#30)

`MeshMapEncoding.encode` is the editor's `MeshMapBake.Encode` without its
PNGs, and the same bytes where the two overlap (`MeshMapEncodingTests`,
against Vixen's own bakes). It is the quantisation of every plane
`MeshMapPlanes.of` gives, which changes three things:

- **A wide bake is encoded at its own shape.** Vixen's images were
  `Resolution` square whatever the bake's height, and a 512 × 256 bake
  wrote a 512 × 512 image whose lower half was opaque black.
- **The ids will be coloured as the planes colour them**, by the bake's
  palette or as the packed colours they are. Vixen's took every id's
  golden-ratio hue (`IdColour`) whatever `IdPalette` and `IdsAreColours`
  said. Neither the ids nor the islands are encoded until their colours
  are ported (#33).
- **Every map is encoded**: the colour (red, green and blue), the opacity,
  the edges, the borders, the bounds and the density as well. Vixen's
  encoding predated them and wrote none, although its bake produced them.

The rest is kept: the top row first, a direction stored about a half, a
measurement with no range written as a flat half with a scale of zero, and
every byte rounded half to even.
