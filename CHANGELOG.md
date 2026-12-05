# Changelog

Where the port gives a different answer from the frozen C# Vixen on the
same input, by decision. A Vixen bug fixed in passing is written beside its
comparison, in the code and the tests; this lists the behaviour changes a
user of Vixen's output would notice.

## Unreleased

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
