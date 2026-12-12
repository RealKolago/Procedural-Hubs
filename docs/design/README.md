# Design studies

[Project overview](../../README.md) · [Architecture](../architecture/README.md) · [Roadmap](../../ROADMAP.md)

## Studies 01–04 · Ports and construction

The early concepts explored industrial frames, smooth shells, installed modules and interchangeable end fittings. The following decisions supersede inconsistent details in those sketches.

- A **Bionic Truss** uses branching struts between collars. An **Organic Shell** blends wide curved surfaces around openings. A **Hex Lattice** would repeat ordered cells. The first two appear in the viewer.
- An open structure defaults to an unobstructed ring. A closed structure can use a blind cover or a pressure hatch. An EVA exit needs a pressure hull and space for a Kerbal outside. An ordinary cover does not provide an exit.
- Mount optional grab rails around the cylindrical neck, behind the contact face. Keep the flange clear even when a neighboring module is fitted. Favor consistent hand clearance over proportional rail scaling. Hide rails on Pico-sized fittings by default.
- Offer white, dark and bare-metal collars independently of the body material. Match texture scale and panel spacing to surrounding parts. Optional local materials depend on [permission and UV compatibility](../licensing/README.md).
- Keep separate controls for body proportions, structural density, port extension and the blend at the root. A smooth profile must end at a flat circular mating plane.

## Study 05 · Layouts

![Plan views of the twelve radial layouts](layouts.svg)

Look down the top axis. Zero degrees points to twelve o’clock. Angles increase clockwise. The center represents the axial pair. The table counts only side positions, including a dedicated hatch where present.

| ID | Layout | Side positions | Angles in degrees |
| --- | --- | ---: | --- |
| 01 | Inline | 0 | None |
| 02 | EVA spacer | 1 | 0 |
| 03 | Opposed | 2 | 0, 180 |
| 04 | Elbow | 2 | 0, 90 |
| 05 | T-junction | 3 | 0, 90, 270 |
| 06 | Y-junction | 3 | 0, 120, 240 |
| 07 | Cross | 4 | Every 90 |
| 08 | Pentagon | 5 | Every 72 |
| 09 | Hexagon | 6 | Every 60 |
| 10 | Octagon | 8 | Every 45 |
| 11 | Dodecagon | 12 | Every 30 |
| 12 | Custom | 5 | 0, 55, 145, 215, 295 |

The default hub retains a top and a bottom connection. One ordinary side node plus those two gives an axial T. Preset 05 instead describes a T in the radial plane. Disabling either axial connection is a proposed option. A hatch reserves a side position and must remain clear.

### Editor targets

Support regular layouts from 0 to 16 side positions, named presets and custom angles. Link all diameters, group them by top, bottom and sides, or edit each separately. Provide numeric entry as well as quick choices.

| Preset family | Nominal diameters in metres |
| --- | --- |
| Small parts | 0.15625, 0.300 (Pico), 0.3125, 0.625, 0.9375 |
| Main range | 1.25, 1.875, 2.5, 3.125, 3.75, 4.375, 5 |
| Large structures | 6.25, 7.5, 10 |
| Custom | User-defined within the validated geometry limits |

These are proposed editor shortcuts. The 0.300 m Pico fit and 0.3125 m preset are distinct. The ring width in the drawings is schematic.

## Study 06 · Three-dimensional comparison

![Bionic Truss and Organic Shell for every layout](comparison.png)

Download [viewer.html](viewer.html) and open it locally. Select a layout, switch styles and drag to rotate. Use **Top** to compare angles with Study 05. The EVA spacer keeps a closed inner body in both styles. Its truss reinforces the hull.

The viewer generates a mesh in memory from the layout angles and an implicit surface. It illustrates the shape only. It does not simulate airtightness, loads, collision, attachment or gameplay. The static images and viewer use original geometry without third-party game textures.
