# Close-up / rolled-camera Auto Color sampling — preview 0.2.3

## Reported evidence

The supplied screenshot shows preview 0.2.2, a close-up character with camera roll -45 degrees and visible background, while Auto Color reports insufficient visible character/background samples. The new log confirms 0.2.2 loaded and records the existing autosave cleanup errors; it does not contain per-region sample counts or a GPU capture. The exact failed count cannot be recovered from that log.

The previous algorithm projected all skeleton bones into one axis-aligned rectangle and classified only pixels outside that rectangle as background. Offscreen limbs/accessories and a rolled or tightly framed body can stretch this rectangle to the entire viewport. In that case the algorithm necessarily finds zero background samples even when empty background is visible between limbs or in corners. This is a confirmed limitation and a strongly supported explanation for the reported image, not a recovered measurement of that original runtime capture.

## Change

Automatic sampling now follows projected body-bone segments with thickness instead of a single all-bones rectangle. The body bone names are taken from Brio's documented bone categories/localizations: waist, spine, head, clavicles, arms, hands and legs. Facial detail, hair and accessory chains are not allowed to expand the whole mask. The actual visible pixels inside these body shapes provide character samples; pixels outside the shapes and a safety margin provide background samples. Offscreen endpoints remain offscreen, so diagonal body shapes do not consume the corners of their enclosing rectangle. Behind-camera endpoints are rejected. Manual/fallback targeting uses the head-to-body segment.

This is still an approximate screen-space skeleton mask, not depth/silhouette segmentation. Garments wider than the skeleton, native game UI, overlapping actors and unusual skeletons can bias sampling. Scene colors are processed locally in memory; screenshot raw pixels used for offline diagnosis are kept only in the ignored `.build` fixture area and are excluded from release archives.

**Show sampling guides (last sample)** displays green body areas for the most recent sample. These plugin overlay guides are excluded from the pre-ImGui capture. They are static diagnostic guides: resample after camera/pose changes. Errors now report actual accepted character/background sample counts, separately, rather than the generic “brighten the scene” message. The algorithm does not substitute a made-up palette when samples remain insufficient.

## Checks

The normal suite passes 2,189 assertions. Seven new checks reproduce the zero-background full-frame rectangle failure, verify a diagonal mask with offscreen endpoints preserves both sample groups and their distinct colors, check empty corners remain background, and verify center/behind-camera projection behavior.

An optional offline run uses unmodified RGBA pixels extracted from the supplied 3834x2080 screenshot and manually annotated approximate body segments. It found **4,991 character** and **19,116 background** accepted samples, passing one additional check (2,190 total for that run). The annotation is not the actual runtime projected skeleton and the screenshot includes UI that the live pre-ImGui capture should exclude. This proves that visible content in the supplied image can support analysis with the revised mask, not that GPU capture/projection or the rendered palette has been runtime verified. See `evidence/screenshot-analysis-0.2.3.log`.

## Focused test

Unload the old preview, extract 0.2.3 into a new folder, and update the developer-plugin DLL path. Keep normal Brio disabled. Preserve the same pose, camera and lighting for this test. Enable Auto Color, click Sample scene colors, then enable Show sampling guides. Confirm green regions follow the visible body rather than filling the frame. Check that character/background sample counts appear and Applied RGB matches Requested RGB after successful sampling. If it still fails, the new message provides the actual counts; include that message and the guides in the next screenshot. Test the corrected RGB values at a conservative brightness, since 0.2.2 corrected their engine encoding.

No live plugin/config/autosave files were deleted or had permissions changed. The unrelated ReadOnly autosave cleanup errors remain outside this release.
