# Portrait Light 0.4.0-rc14 — unofficial modified Brio build

Prepared 2026-12-14. This project is independent of the official Brio releases.
Brio is by Minmoose, Asgard, and its contributors. Their copyright, license,
acknowledgements, source notices, and contributor list are preserved.

Portrait Light modifications (2026): automatic photographic light placement,
scene/character color sampling, group targeting, light color encoding, UI, a
separate installer identity, a check that prevents running beside official Brio,
tests, build scripts, and release packaging. New Portrait Light code is offered
under GNU GPL version 3. Existing third-party components retain their licenses.
See LICENSE, THIRD-PARTY-NOTICES.md, CREDITS.md, and LICENSES/.

This is free software: recipients may modify and redistribute it under the
applicable license terms. It comes WITHOUT ANY WARRANTY, including implied
warranties of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.

## Two license notices in Brio

Brio's LICENSE file, README and GitHub listing specify GPLv3. A footer in Brio.cs
says Brio is licensed under AGPLv3. Both notices are still present upstream as of
2026-12-14. Both are retained unchanged here, with both full license texts.

This distribution is prepared to satisfy either reading:

- Section 13 of GPLv3 and of AGPLv3 permits combining works under the two licenses
  and distributing the result, with each part keeping its own license.
- The complete corresponding source, build scripts and license texts accompany the
  binary at no charge, as both licenses require.
- AGPLv3 section 13 adds a source offer for people who use a modified program over a
  network. Brio's optional web interface only listens on the user's own computer. The
  plugin window shows where to get the source.

Treat Brio-derived files as possibly AGPLv3 if you reuse them. Only Brio's authors can
say which license they intended, and they have not been asked. This is the
distributor's compliance approach, not legal advice. No upstream endorsement or
trademark permission is claimed.

## Matching source

The companion `PortraitLight-source-0.4.0-rc14.zip` contains modified Brio, the
Brio.API submodule contents, Portrait Light source, tests, build and packaging
scripts, exact dependency packages, dependency source archives, and notices.
Publish the matching source archive alongside the binary, with equivalent
access at no extra charge and a clear link next to the binary download.
Linking only to unmodified upstream Brio does not provide this modified source.

Support for this modified build belongs with the release distributor:
https://github.com/MagworksXIV/PortraitLight/issues. Do not report Portrait Light
problems to upstream as official Brio bugs.
