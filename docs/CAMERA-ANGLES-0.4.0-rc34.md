# Camera angles, matching a picture, pages and outlines (0.4.0-rc34)

## Pages

The Portrait Light tab has three pages, switched at the top while posing:

- **Scene**: Camera, Background and Water.
- **Light**: Subject, Lighting, Light levels, Color from the scene, Lights, Presets and Advanced. The tab opens here.
- **Extras**: Character outline, the picture with its border and effects, and the license.

## Camera angles

**Scene, Camera** moves Brio's free camera to one of these, aimed at the character chosen under Subject:

| Angle | What it is |
|---|---|
| Close-up | The head and shoulders at eye level |
| Half body | From the waist up, at eye level |
| Full body | Head to toe, from chest height |
| Low angle | From below the waist, looking up |
| Worm's eye | From the ground at the feet with a wide lens, looking up past them |
| High angle | From above, looking down a little |
| Bird's eye | From high above, looking steeply down |
| Three-quarter | From the side of the face, half body |
| Profile | From the side, half body |
| From behind | Over the back |
| Dutch tilt | Half body with the camera turned to one side |
| Selfie | Close and a little above, with a phone's wide lens |

- Each angle is worked out from the character's own head, waist, knees and feet, so it fits small and tall characters alike,
  and from the way the body faces. **From the other side** mirrors the angles that are to one side.
- If the picture is cut to a shape (Extras, Picture shape), the angle fills that shape rather than the whole screen.
- **Light it again** (on at first) runs Auto Light once the camera is in place, so the lights suit the new view.
- If the camera in use is not a free camera, a new one named "Portrait Light camera" is made in Brio's camera list. Move it
  on from there with Brio's free camera keys. **Back to the camera before** undoes the last move.

## Matching a picture

Under **Match a picture**, choose a drawing or photo with the camera angle you want. Then click on it to mark:

1. the middle of the head,
2. the waist,
3. between the knees,
4. the ground between the feet,
5. the horizon: where the camera's own height is in the picture. For a camera on the ground it is at the feet, and for one
   at eye level it is at the eyes. **Horizon tilt** is for a camera turned to one side.

At least two marks are needed. The head, the feet and the horizon work best, and the waist and knees help find the lens.
Leave out what the picture does not show. Right-click a mark to take it away.

**Match the camera to the picture** finds the camera that puts your character's head, waist, knees and feet where the
marks are, and moves the camera there.

- **Lens**: Auto finds the lens from the marks. Marks along one standing body only say a little about it, so if the
  perspective looks stronger or flatter than the picture's, choose **Wide**, **Normal** or **Long**.
- **Camera side**: on the side the camera is on now (turn it around the character first if you like), or in front.
- **Show it over the game** lays the picture over the game, faded, with its marks, to line up the pose with. It is not
  saved in pictures. **Cut saved pictures to its shape** gives saved pictures the picture's shape.
- The section says how close the match is, how wide the lens is, and how high the camera is.

It copies the camera, not the pose: pose the character with Brio as usual. The picture is only shown in the panel and over
the game, and is not copied or saved anywhere.

## Outlines for each character

Extras, Character outline lists everyone in the scene, each with their own outline color. **Everyone** sets them all at
once, and says "Mixed colors" when they differ.

## Checks

- Aiming: a camera aimed a way looks that way, up is up and right is right, the field of view is the screen's height, and
  roll turns the picture by its angle. The view is built the way Brio's free camera builds it.
- Every angle, for a small, a usual and a tall character facing three ways, from both sides, on the whole screen and on a
  cut: the camera is above the ground and has the angle's lens. The character fills the frame as the angle says, and the
  camera is the right way around them. Low angles look up and high ones look down, and the other side is the mirror.
- Matching: for 60 random cameras with a known lens, the marks they make give the same camera back, to 2 cm and half a
  degree. With the lens found, the character lands on the marks every time. Two marks without a horizon give a level
  camera and say so, and one mark is refused. A worm's eye drawing puts the camera on the ground looking up, and a tilted
  horizon turns the camera by its tilt.
- In game, once the camera has moved, Portrait Light checks that the head lands where it was planned. If it is off, the
  section says so and the log records both places.

Not tested in game.
