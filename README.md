# Procedural Hubs

Build a station junction around the modules you already have. Procedural Hubs is a planned extension for Kerbal Space Program 1 and [Procedural Parts v2.8.0.0](https://github.com/KSP-RO/ProceduralParts/releases/tag/v2.8.0.0). The goal is to let builders choose the position, diameter and finish of each connection in the editor.

**Status — design prototype.** This repository contains design studies and a standalone viewer. There is no KSP plugin or installable release yet.

![Twelve hub layouts. Each pair shows a Bionic Truss on the left and an Organic Shell on the right.](docs/design/comparison.png)

## Explore the designs

Download [viewer.html](docs/design/viewer.html) using GitHub’s **Download raw file** button and open it locally in a browser. It works offline. Drag the model, switch construction styles or use **Top** to inspect the port angles.

- **02 · EVA spacer** fits between two station modules and adds one side exit. The yellow rails wrap around the neck behind the rim.
- **05 · T-junction** keeps two opposing side connections in line. **06 · Y-junction** divides the same three positions evenly.
- **12 · Custom** illustrates five individually positioned connections. The [plan view](docs/design/layouts.svg) shows the ports hidden behind each body.

The first in-game prototype will focus on stable stack attachment, resizing and save compatibility. Docking, crew access and resource storage require separate tests.

## Project guide

| Document | What to look for |
| --- | --- |
| [Design studies](docs/design/README.md) | Layouts, size presets, materials and end fittings |
| [Proposed architecture](docs/architecture/README.md) | Geometry, node identity and editor behavior |
| [Roadmap](ROADMAP.md) | Milestones and acceptance tests |
| [Licensing and compatibility](docs/licensing/README.md) | Asset permissions and optional mod support |
| [Contributor instructions](AGENTS.md) | How to change and verify this repository |

## License

The project's original software is available under the [MIT License](LICENSE). We intend to distribute the mod free of charge. Third-party material retains its own terms. See the [asset policy](docs/licensing/README.md) before contributing textures or models.
