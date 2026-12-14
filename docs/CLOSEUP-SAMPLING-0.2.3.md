# Close-up / rolled-camera Auto Color sampling — preview 0.2.3

## Reported evidence

A tester reported that close-up framing with a rolled camera failed with insufficient character/background samples even though the background was visible. The log did not contain per-region sample counts, so the exact failed count is unknown.

The previous algorithm projected all skeleton bones into one axis-aligned rectangle and classified only pixels outside that rectangle as background. Offscreen limbs/accessories and a rolled or tightly framed body can stretch this rectangle to the entire viewport. In that case the algorithm necessarily finds zero background samples even when empty background is visible between limbs or in corners. This is a confirmed limitation and the likely explanation for the report.

## Change

Automatic sampling now follows projected body-bone segments with thickness instead of a single all-bones rectangle. The body bone names are taken from Brio's documented bone categories/localizations: waist, spine, head, clavicles, arms, hands and legs. Facial detail, hair and accessory chains are not allowed to expand the whole mask. The actual visible pixels inside these body shapes provide character samples; pixels outside the shapes and a safety margin provide background samples. Offscreen endpoints remain offscreen, so diagonal body shapes do not consume the corners of their enclosing rectangle. Behind-camera endpoints are rejected. Manual/fallback targeting uses the head-to-body segment.

This is still an approximate screen-space skeleton mask, not depth/silhouette segmentation. Garments wider than the skeleton, native game UI, overlapping actors and unusual skeletons can bias sampling. Scene colors are processed locally in memory; diagnostic images are never included in releases.

**Show sampling guides (last sample)** displays green body areas for the most recent sample. These plugin overlay guides are excluded from the pre-ImGui capture. They are static diagnostic guides: resample after camera/pose changes. Errors now report actual accepted character/background sample counts, separately, rather than the generic “brighten the scene” message. The algorithm does not substitute a made-up palette when samples remain insufficient.

## Checks

The normal suite passes 2,189 assertions. Seven new checks reproduce the zero-background full-frame rectangle failure, verify a diagonal mask with offscreen endpoints preserves both sample groups and their distinct colors, check empty corners remain background, and verify center/behind-camera projection behavior.

An optional offline run on a private test image with manually annotated body segments also accepted enough samples. The annotation is not a runtime skeleton, so this does not verify GPU capture, projection or the rendered palette in game.

## Focused test

Preserve the same pose, camera and lighting for this test. Enable Auto Color, click Sample scene colors, then enable Show sampling guides. Confirm green regions follow the visible body rather than filling the frame. Check that character/background sample counts appear and Applied RGB matches Requested RGB after successful sampling. If it still fails, the new message provides the actual counts. Test the corrected RGB values at a conservative brightness, since 0.2.2 corrected their engine encoding.
