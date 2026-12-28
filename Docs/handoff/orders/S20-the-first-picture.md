# S20: The first picture

*Order of 22 December 2026, for a coder. Done on 27 December 2026 together with [S23](S23-a-thousand-times.md): fourteen names stand at first glance.*

Three people who had never seen the app looked at six silent films without captions. All three, each alone, stumbled over the same place: the view "Everything" (`overview`), the first picture anybody sees. "Everything at once, and the labels lie on top of each other." They are right. More than thirty names stand there at rest; our rule is fourteen at first glance (lesson 1 in `1-theory.md` part 6).

## What to do

In "Everything", with nothing pointed at and the camera where the view put it, at most **fourteen names** stand. These, in this order of weight:

1. **The path:** Big Bang · Life begins · The present.
2. **The sizes:** Everything we can see · Milky Way · The Sun · A village. Each with its size in the small second line. No "times wider" here; the ribs count for themselves, and the view "Cosmos" says it.
3. **The years:** 13.8 bn years ago · 1000 BCE · 2000. No other year, no "Now" beside "The present".
4. **The lands:** United States · European Union · China.

One place is left free for the note that passes by ("Oxygen fills the air"). It may never lie on another name. If its place is taken it waits or stands elsewhere.

**The others are not gone.** They come when somebody comes nearer (the camera a fifth closer than the view put it) or points at the tier they belong to: at a blade or a body the sizes, at the line the years, at the map the lands. They come and go softly, in about half a second, never all at one frame. Whoever goes back out has the fourteen again.

- The button "Why are you here?", the heading, the legend and the bar at the foot stay as they are.
- Upright (1080x2160): the same list; if two of them collide, the lower one in the list goes.
- The other views keep their names. The tour, the films (`Tools/look/films/space.txt`) and the headset keep working: where the tour highlights something, its name stands.
- No forms, colours, camera or numbers change.

## How it is proven

- A check in the smoke run of the view: count the names standing in "Everything" at rest, more than fourteen is a problem; and any two name boxes that overlap is a problem.
- Pictures before and after, 1920x1080, 1024x576 and 1080x2160: at rest, a fifth nearer, pointing at a blade, at the line, at the map.
- All four suites (`look.py test`) with 0 problems, `look.py race` without a new entry.

## Where it stands

**Open.** Begun on 22 December 2026 and stopped the same evening, before anything was built or tested. The draft lies on the local branch `forms-space` and is in no build. Whoever takes it up may start from it or from nothing.
