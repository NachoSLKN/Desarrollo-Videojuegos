# Rockwell source art

| Editable file | Contents | Runtime location |
| --- | --- | --- |
| [RockwellSky-Layered.psd](RockwellSky-Layered.psd) | A 2048 × 1024 equirectangular document with separate Day and Night groups. Zenith, horizon, sun, moon, and stars are editable. A hidden group contains the direct Unity renders. | `Assets/_IronGiant/Art/Environment/Rockwell/Sky` contains the procedural shader, material, preset and separate cloud cutouts. |
| [RockwellTrafficPrint-Layered.psd](RockwellTrafficPrint-Layered.psd) | 512 × 512 paint detail with neutral albedo, print grain, panel accents and wear. | `Textures/RockwellTrafficPrint.png` under the Rockwell environment folder. |
| [RockwellLighthousePrint-Layered.psd](RockwellLighthousePrint-Layered.psd) | 512 × 512 painted seams, grain and wear for the striped tower. | `Textures/RockwellLighthousePrint.png` |
| [RockwellSubstationPrint-Layered.psd](RockwellSubstationPrint-Layered.psd) | 512 × 512 field of seams, fasteners, grain and scuffs for the station. | `Textures/RockwellSubstationPrint.png` |

The sky was rendered from the current Unity material and projected to a panorama. Its paint layers were reconstructed from those renders. The equirectangular PNG references are in [Exports](Exports). Rockwell's day/night transition continues to use the procedural shader, and the comic clouds are independent scene billboards.

The three paint textures are grayscale multipliers. Keep the 512 × 512 canvas and neutral base when editing them. Export the visible composite over the matching Unity PNG and preserve its sidecar metadata. The existing toon material multiplies the print by the asset color, preserving vehicle paint and the lighthouse's red and cream bands. The car PSD is an editable overlay for the vendor meshes. Any original vendor maps stay in their source package.
