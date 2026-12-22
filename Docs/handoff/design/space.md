> *Design note from 21 December 2026 on the expanding grid of the red tier, kept as it was written before it was built. It is built: `Assets/Scripts/Matter/`, described in [ARCHITECTURE.md](../../ARCHITECTURE.md).
> The part to keep in mind for the whole design is the law: our own place is the trunk, everything else runs outward on one curve.*

# The grid of space: space opening inside space

## What the user asked, over the months, and once more now
"there's still a problem at the first tier in the physical universe layer with the expanding grid. We need to show space expanding inside of space on the grid. We should have already mathematically calculated the expansion rate as the clock turns, but we fundamentally need to fix the way that this space exponentially expands so that we blow up to the Earth scale, and then we continue to blow up."
Earlier, from the commits that tried: one ray for each power of ten "all radiating from the Big Bang", "the gap between neighbouring rays grows by a constant factor outward, so the fan opens like a horn; inner rays emerge from our track as it widens, outer ones grow thicker and fainter, cross-arcs grow with distance"; "finer rails emerge from the inner track, branch off their parents as their cell inflates"; "continuous, no step changes, no rectangular regularity"; "the inner track reads Earth's radius when life begins"; "every inner cell pushing everything beyond it out". And always: "too much line clutter", "point cloud with a boundary outline rather than wireframes".

## What is wrong today
Every power of ten has the same width (`MatterLayout.UnitsPerDecade`), so the lines run side by side like a road and nothing looks as if it grew. The collapse of the Sun's cloud puts a wall in them. After the Earth they fade out, although our own scale goes on shrinking to a village and a person.

## The law (tried in sketches, chosen)
The trunk is always our own place. As the clock turns, the picture zooms in on it, a tenfold every so many degrees, without a jump: `home(u)`, the size of the trunk in metres, falls evenly in the clock's angle from everything there is (4e23 m at first light) through the galaxy (1e21 m, near 13 billion years ago) to the Earth (6.4e6 m, exactly when the Earth forms, 4.54 billion years ago), and then evenly on to one person (1 m) where the human branch begins.
A shell of space of a fixed size leaves the trunk when the trunk has its size, and from then on runs outward exponentially:

    theta  = angle turned since the Big Bang (0 to 270 degrees; linear in the arc u)
    born(L) = the angle at which log10 home = L
    rho(L, theta) = r1 * (exp(b * (theta - born(L))) - 1)        r1 about 0.22, b about 1.25 a radian (doubles every 32 degrees)

So all arms are the same curve, turned: a nautilus. Each new one opens inside the last. Space that nothing binds also grows by the real scale factor a(t) (`MatterLayout.ScaleFactor`): shells larger than about 3e22 m keep their distance in units of today's size, so they leave the Big Bang together and drift outward a little more.
What is honest to say: the swing outward is mostly our zooming in; the drift by a(t) is space itself growing. The help text says both.

Inverse, for a pixel: `tau = ln(rho / r1 + 1) / b`, `born = theta - tau`, `L = home at born`.

## The form (chosen from four): solid shells, space inside space
Every power of ten is a shell round our line, open toward the viewer: a dark surface that hides what is behind it, lit along its rim (the arm, in the clock's plane), with cells woven into it that are nearly square, ride outward with the flow, grow, and split into smaller cells when they are large enough. From the front it is an amphitheatre of petals; from the side a nautilus. Directions run from 0 (outward in the clock's plane) to at most 85 degrees behind; nothing reaches inside the ring.
Light: rims strong, cells faint, the inside of a shell a little brighter near the trunk. A slow swell runs outward through the shells, one after the other. Nothing stands still: cells and dust ride outward for ever.
The bodies (supercluster, Milky Way, the Sun's cloud, Sun, Earth) ride on the rim of the shell of their own size, where they form, and grow with it a little; each is a neighbour of its shell, never far from the trunk when it is born.
The names of the shells stand at their rims about 60 to 75 degrees after birth: our supercluster, Milky Way, a light-year, Solar System, Sun to Earth, the Moon, Earth, a country, a village, you.
Where life begins the green tier grows inside the Earth's shell; where people begin the blue inside the green. The red goes on outside them, faint, and does not end at the Earth.
