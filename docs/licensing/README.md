# Licensing and compatibility

[Project license](../../LICENSE) · [Design requirements](../design/README.md)

The project intends to publish free releases. The [MIT License](https://opensource.org/license/mit) permits commercial reuse of covered software with the required notices. The project’s distribution plan does not add a noncommercial restriction. No separate blanket license for future artwork has been selected.

## Integration strategy

[ADR-0001](../architecture/ADR-0001-standalone-architecture.md) requires a standalone core. Ship original default materials. Keep compatibility patches and any provider-specific dependencies optional. Detect optional packs locally and show their options only when the required files are present and the intended use is permitted. A local reference avoids bundling a file, but does not by itself establish permission. A matching color scheme can use independently created textures.

Review the exact release and file before importing, editing or referencing third-party content. A mod listing or the license on a plugin DLL can differ from the terms on artwork. The table records research leads and implementation decisions. No third-party artwork is included or cleared by this document.

| Project | Evidence and scope | Proposed action |
| --- | --- | --- |
| KSP 1 | Proprietary game installation | Keep game files and assemblies outside the repository. Use original stock-style finishes. |
| [Procedural Parts v2.8.0.0](https://github.com/KSP-RO/ProceduralParts/blob/v2.8.0.0/GameData/ProceduralParts/Licence.txt) | Package license is CC BY-SA 3.0. [STTextures.cfg](https://github.com/KSP-RO/ProceduralParts/blob/v2.8.0.0/GameData/ProceduralParts/STTextures.cfg) describes side and end maps. | Evaluate an independently written config reader for permitted local packs. Verify individual credits, UVs and [ShareAlike terms](https://creativecommons.org/licenses/by-sa/3.0/) before adapting content. |
| [PicoPort](https://github.com/linuxgurugamer/PicoPort/blob/master/LICENSE) | CC BY-NC-SA 4.0 | Provide a 0.300 m fitting for a separate part. Matching diameter alone does not provide docking behavior. |
| [ReStock](https://github.com/PorktoberRevolution/ReStocked/blob/master/Distribution/Restock/license.txt) and [ReStock+](https://github.com/PorktoberRevolution/ReStocked/blob/master/Distribution/RestockPlus/license.txt) | Reserved artwork with limited named exceptions | Check the asset author and exact exception. Request permission for other reuse. |
| [Station Parts Expansion Redux](https://github.com/post-kerbin-mining-corporation/StationPartsExpansionRedux#licensing) | Reserved artwork, including models and textures | Use original endcaps. Request permission for local artwork references after a working prototype exists. |
| [Near Future Construction](https://github.com/post-kerbin-mining-corporation/NearFutureConstruction#licensing), [Electrical](https://github.com/post-kerbin-mining-corporation/NearFutureElectrical#licensing), [Spacecraft](https://github.com/post-kerbin-mining-corporation/NearFutureSpacecraft#licensing) and [Far Future Technologies](https://github.com/post-kerbin-mining-corporation/FarFutureTechnologies#licensing) | Reserved art assets | Include specific files in the Nertea / Post-Kerbin Mining Corporation request. |
| [B9 Aerospace](https://github.com/blowfishpro/B9-Aerospace#license) and [Bluedog Design Bureau](https://github.com/CobaltWolf/Bluedog-Design-Bureau) | Project-level CC BY-NC-SA 3.0 and 4.0 respectively, with possible component exceptions | Check exact file terms. Keep restricted derivatives separate from MIT software. |
| OPT, Tantares, Realism Overhaul and third-party recolors | Individual sources and permissions unresolved | Treat as compatibility candidates only. |

Ask separately about loading installed textures, referencing endcap and rail models, adapting UVs and publishing optional configuration patches. Record any limits. No permission request has been sent.

## Asset record

For each third-party file, record the upstream project, author, exact revision, original URL and path, SHA-256, license and notices, edits, intended use and permission evidence. Identify whether the release includes the file or references a local installation. Check license compatibility before combining works. Do not publish private correspondence without consent.

Before release, test the default installation, each supported optional pack and a saved craft after optional assets are removed. A missing finish must never change physical geometry.
