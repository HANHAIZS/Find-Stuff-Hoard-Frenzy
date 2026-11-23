# Reference-matched star positions — 2026-11-23

The original navy-only fit left a dark inset between gold and white. Matched original PNG silhouettes to the user reference after registering the blue plate. Gold scale is approximately5–6%larger with independent center refinements. Preserve source images, aspect, transform scales/pivots and runtime animation. Unity PrefabUtility edited only six RectTransform position/size vectors; builder values match. Read-back and Git diff confirm no other prefab changes.

| Fill | Size | Position |
|---|---|---|
|Left|112.23412×109.60656|−131.03724,136.53476|
|Center|132.72951×122.23113|−0.69075,165.27876|
|Right|112.32024×110.44824|129.94107,136.08463|

Strengthened existing contour regression: exposed original navy area below0.3%; permit8source pixels at the inner-wall shadow transition, with less than2.5%gold beyond that allowed wall. Old left fill failed with1.0554%navy exposed (jobaf67d4030f074e33b80fd591713aba9f). New full victory suite11/11passed (job260c9c11e3224758acccf192e3af228c), including sequential elastic stars, interrupted/reopened motion,1/2/3star states, Continue, energy/final-level navigation and both portrait captures. Screenshots before/after visually inspected against supplied reference; no phone-profile sweep or build.

An intermediate test attempt was rejected because Editor was playing; a second run was interrupted by delayed script reload and was discarded. After synchronous import, the final run passed. Unity Test Framework1.1.33logged its BackgroundWatcher null exception on Play Mode exit (PlaymodeLauncher.cs113); no project exception was reported in the final run. Temporary image-analysis libraries live under/private/tmp, not project dependencies. No real save mutations: test fixtures use MemorySaveStore.
