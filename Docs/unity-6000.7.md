# Unity 6000.7.1f1: what it offers this project, what was tried, what was taken

"Unity 7.1 F1" is Unity 6.7 LTS, first patch: 6000.7.1f1. (Unity 7, 7000.x, is a separate alpha.) The project runs on it since December 2026. Everything
new in 6.6 and 6.7 was read through, and what looked useful was built into a copy of the app and measured there.

Measured on an NVIDIA GeForce RTX 2080 Ti, Vulkan, an AMD Ryzen 9 5900XT, 1920 x 1080, 4x MSAA, while other programs were building on the same
machine. Comparisons ran in turn and give medians; a single value can be off by a fifth. Nothing was measured in a headset.

## Taken

| What | Where | What it brings |
| --- | --- | --- |
| Screen-space reflections, new in URP 17.7 | the sea of the present is a dark mirror for lands and gold; half resolution, off where no water is in the frame | 0.8 to 1.0 ms of the graphics card's time where it is on |
| Burst, now built into the editor | the clock's bend (`Core/WarpMath.cs`), labels, time axis, streams' names | the main thread needs 13 to 51 % less for a frame in the eight places looked at. In the clock's views a whole frame is 28 to 46 % shorter; close to a coast or a city it is as long as before, because there the graphics card sets the pace |
| Vulkan first on Linux | player settings | 0.3 to 2.0 ms a frame less than with OpenGL |
| Stripping of unused post-processing and 2D shader variants | URP's global settings, `Assets/Settings/WhyPost*.asset`, `Editor/ShaderTrim.cs` | shaders in the player 10.4 to 2.1 MB |
| Dithering | the camera, not in the economy's hills, whose colours are measured | the rings in dark glows are gone, for 0.04 ms |
| Input System 6.7 as a core package | the old input manager is off | |
| Foveated rendering and render regions (OpenXR 1.19) | the headset | not measured: no headset at hand |

Found on the way, not a feature of the new version: the tour's 143 pictures were shipped uncompressed because their size was not a power of two. At
1024 x 512 they compress, and the player shrinks from 550 to about 260 MB, the headset's data from 417 to 136 MB. And the layers are now uploaded
while the next ones prepare: the start is not faster, but its longest freeze halves (511 to 219 ms, median of 45 starts).

## Tried and left

| What | Why not |
| --- | --- |
| Temporal anti-aliasing, STP | calmer coasts, but a fifth of the sharpness gone, names blur and moving lights smear: points and ribbons write no motion vectors |
| Surface cache light (instead of Enlighten) | floods the valleys: slopes lose their shape and colours their meaning; twice the card's time on a coast |
| AgX tonemapping | 10 to 13 % darker and hues drift by five degrees. Here colour is the message |
| 64-bit colour, other bloom filters | nothing one can see |
| Shader warm-up on the desktop | after the first start no shader costs more than 7 ms |
| Ambient occlusion in the volume | a darkness that means nothing would read as data |

## Left for another day

* IL2CPP for the Linux player: its module has to be added in the Unity Hub.
* `MeshRenderer.SetShaderUserValue` for `Economy/Layers/HillActivityLayer.cs`, which colours its renderers one by one.
* Handing the reading of the texts at the start (`GraphRoot`, step 1) over several frames; it freezes the loading screen for 0.3 to 0.6 s.

One rule comes with it: an effect added in `GraphRoot.SetupPostProcessing` has to be added to `Assets/Settings/WhyPost.asset` and `WhyPostXr.asset` too,
or a build draws without it (see [ARCHITECTURE.md](ARCHITECTURE.md)).
