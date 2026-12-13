# OBÓZ — isolated arrival film trial, 13 December 2026

Owner request: “To ma być próba na razie tego filmiku. Zróbmy jak najlepiej.”
Scope: eight existing League fighters including Brax and Nyxa, one original
BRAXHORN BX10006 bus, separate driver and original camp trainer. Drive to the
gate, open it with sound, reach the bus bay, disembark with luggage, greeting.
The owner explicitly requested a separate film without APK.

## Isolation

This branch adds `unity-camp-arrival-preview` and film-only preparation tools.
Only this branch's manual `oboz-life-review.yml` is changed. It runs a custom
Unity Editor recording method, never Android, BuildPlayer or release publishing.
Original camp, R1, Champions, build request files and game workflows are untouched.
The film is based on successful Obóz #72 source b9aa8002135c9c5479e181bf0f2bf058ed7df1db.
It does not claim that #72 contains the new cinematic.

## Sources and film additions

- Original eight Liga v271 models and source texture/skin weights, hash checked.
- Original trainer V4; existing city Rocketbox Business_Male_01 as driver.
- Original BX10006 GLB, 33 seats, original wheels and two front door leaves.
- Original camp gate dimensions/sign, island/bull, bay/shelter, PBR/HDRI and trees.
- Only the entrance portion is staged. This is not a new copy of the whole camp.
- New choreography, cameras, rounded duffel props and original synthesized sound.
- The bus has no luggage hatch. Luggage exits through its actual front doors.
- Only 32 short League movement clips are prepared; combat animation is excluded.

## Timeline

0–7s approach and braking; 8–12s gate opening; 12–24s entry and bus bay;
24.2–25.8s doors; eight departures from 26s at 2.5s intervals; greeting until60s.
Native recording:1280×720,24fps,1440frames. Images are rendered by Unity6000.0.58f2.
MP4: H.264/AAC, stereo48kHz, original sound design mastered toward−18LUFS.

## Audit before first recording

- Eight C# files pass the repository syntax/local-scope checker. This is not a Unity compiler.
- Python scripts compile; YAML parses;12 shell steps pass Bash syntax checks.
- Source-only preflight passes. Private asset verification runs before Unity in CI.
- Bus route:54.845m;4004 sampled wheel positions stay on existing asphalt;
  body clears the central island by at least3.118m and stops2.985m before the gate.
- Fixed cast formation to stand in front of the trainer, within sidewalk width.
- Blended bag pickup and the transition from rising to walking.
- Preserved model bytes, texture hashes, rig proportions and original shader sources.
- Trigger review found no APK push trigger matching this isolated branch prefix.
- Actual Unity compilation, rendering, texture appearance, skin deformation,
  seating/hand/foot contacts and continuous video still require observed render evidence.

The workflow produces a source manifest, render receipt, MP4 validation and contact
sheet. Completion of encoding alone is not visual approval. Failure preserves
diagnostics; an encoding failure also preserves the frame sequence for recovery.
