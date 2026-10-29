# Original rendering restoration evidence

Source build: Raiders of Blackveil 24202833. This records verified corrections; it is not a claim of complete visual parity.

## Terrain surface

Original materials `sharedassets24.assets/16` (`HO_Ground_VertCol`) and `sharedassets0.assets/407` (`HO_Ground`) use `RogueRush/RR_MasterShader_Splatmap`. Their `_SplatMap` is a blend mask, not base color. The previous generic material fallback displayed this mask as albedo.

The restored shader `Blackveil Study/Original Terrain Splatmap` samples the original four-layer `_B_Atlas`, `_N_Atlas`, and `_P_Atlas`. Their source IDs are `sharedassets0.assets/2118`, `2119`, and `2120`. Raw GPU bytes, GraphicsFormat, all mip levels, wrap/filter settings, and source material parameters are retained. The albedo array is BC1 sRGB; the normal array is BC7 UNorm; the packed array is BC3 UNorm with 12 mip levels.

`Tools/inspect_original_shader.py` decompresses the original Unity shader container and runs Windows `D3DDisassemble` on its embedded DXBC, without executing the game. The reconstructed height/vertex-color blending, whiteout normal blending, world tiling, and packed-channel conversions follow pixel programs 256/257. `_P_Atlas` stores roughness, metallic, AO, and height in RGBA. Despite their names, the three `*_Multiply` controls add offsets before saturation. The final cliff layer bypasses `_Color`, as in the original program.

## Baked lightmaps

Original static batching already transforms UV2 into lightmap atlas coordinates. The extracted renderer still carries its source `LightmapST`. Keeping both unchanged applied the transform twice.

For example, `level10` / `CabinRoof_Cutout (1)` has source UV bounds `(0.843032, 0.311612)` to `(0.996088, 0.464968)` and `LightmapST = (0.154035, 0.154351, 0.843032, 0.311612)`. The restored mesh removes this transform once, while its renderer retains the original transform. Sampling therefore returns to exactly the original atlas coordinates.

`Tools/audit_original_lightmap_uvs.py` checked 23,006 static renderers across 591 mesh files. Maximum float32 round-trip UV error was `5.960464477539063e-08`. Seven source rectangles contain UVs outside the nominal local 0–1 range; those source coordinates are preserved rather than clamped.

`BuildOriginalScenes.RestoreStaticLightmapUvs` reads the untouched source mesh each time and updates existing baked mesh subassets without changing their GUIDs or vertex order. Repeating the command is safe. Future scene rebuilds perform the same correction while slicing static meshes.

## Environment master material

Original `RogueRush/RR_MasterShader` uses `_Color`, not legacy saved `_BaseColor`. For example, `sharedassets1.assets/17` (`MF_Metal_Brass`) stores the actual gold tint `(0.866667, 0.701961, 0.552941)` alongside an unused gray-blue `_BaseColor`. The importer now selects the active source property and ignores stale `_BaseMap` bindings for this shader.

Pixel programs 280/281 and the shader's serialized defaults confirm that an unassigned `_P` samples white. For these constant materials, smoothness is `1 - saturate(1 + _Roughness_Multiply)` and metallic is `saturate(1 + _Metalness_Multiply)`. The brass example restores smoothness `0.5` and metallic `0.75`. Materials with a packed texture or vertex-color packed data are not falsely treated as constants.

## Editor refresh

First run `Tools/extract_original_scenes.py --data <RoB_Data> --project <project> --materials-only`. This updates the existing catalog and referenced source texture arrays without rebuilding scenes. Then run **Blackveil Study → Original Scenes → Restore Source Rendering** in Unity. The entry point is `BlackveilStudy.BuildOriginalScenes.RestoreRendering`. It refreshes materials and repairs existing static lightmap UVs; no player build is required.

## Remaining scope

Most original custom shaders still use the project's generic URP fallback. Main environment triplanar/floor blending, textured packed channels, player-dependent fill lighting, character shading, particles, water, and source reflection probes need separate source-specific restoration. The restored terrain surface uses the current URP lighting implementation. Shader compilation and visual acceptance are performed by the coordinated Editor validation, separately from the source-data audits above.
