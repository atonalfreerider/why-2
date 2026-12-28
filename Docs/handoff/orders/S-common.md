# Rules for the builders of S1 to S6

From track 1, 22 December 2026 · for track 2

- Read [../forms.md](../forms.md) first: it decides how things look. Then your order. Then [../2-coding.md](../2-coding.md), parts 2 to 4.
- You work in a worktree and a branch of your own, with a mirror of your own. **Every** `look.py` call gets `--project <your worktree>`, and `WHY_MIRROR=<your mirror>` stands in front. Build into your worktree (`--out <worktree>/Builds/Look`), and give that player to `shots` with `--player`. Never touch the main folder or `Builds/Linux`, never start Unity by hand.
- Files outside "yours" belong to somebody who works at the same moment. If you must touch one, keep it to a line or two and name it in your report.
- `look.py check` finds errors of C# in seconds. Errors of shaders show only in a build; builds wait for each other (three at a time, about a minute each), so gather several changes before each.
- **Look at your pictures at full size after every build** and compare with forms.md as a stranger would. Go round at least four times: the first version that works is never the one that looks right. Keep the pictures of your best version.
- No films, not even short ones for yourself, and no sound (the owner, 27 and 28 December 2026). What moves is looked at in five or six single pictures, a fraction of a second apart (`then=.2`).
- Light, speed: at most 11 ms a frame at 1920 by 1080, nothing allocated while nothing changes, the phone's counts (`PersonRoot.Phone`, `MoteMeshBuilder.Share` and the like) kept.
- Words on the screen: plain English, British spelling, few, no dashes. Numbers only from the data.
- Commit to your branch with a sentence that says what is better for a viewer, and end the message with `Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>`. Do not push, do not merge.
- Report: branch, last commit, files, what one sees now, what you did not check, where your best pictures lie (full paths), what you would mend next.
