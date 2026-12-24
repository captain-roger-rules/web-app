# Captain Roger Rules Training Programme

Implement the next Captain Roger revision in the existing .NET 10 Blazor WebAssembly PWA. The editable app is under `source/` in the latest Captain Roger ZIP, with its project at `source/CaptainRoger.csproj`. The `site/` from the ZIP and the `_framework/` files on GitHub Pages are publish outputs. Their contents come from a Release build of the source.

The baseline is the build with the opening-page rule list, the Learn and Test buttons along the bottom, stacked Learn attempts, and the gold 8×16 rank favicon and install artwork. The screenshot described an installed desktop window where the main panels and action bar stopped far above the Christmas lights. Use the existing fjord, Captain Roger, blue book, lights, and icon assets.

## Opening page and winter scene

- Remove the large visible Captain Roger title from the opening page. Keep Roger and his greeting near the top left.
- Make the main layout fill the available viewport, with the scrollable rule list extending down to the controls just above the lights. At lower browser zoom, use the available screen space while the type gets smaller. Keep the layout usable at mobile widths and at normal zoom.
- Give boxes backgrounds at about 50% opacity. Keep the text, controls, and focus indicators clear.
- Let the winter background move subtly with page scrolling. Keep the Christmas lights fixed to the bottom of the viewport and visible on the opening page and in Learn and Test.
- Remove the shared bottom action bar background. Put the individual Learn and Test buttons at the bottom left. Put the offline status in its own small box in the bottom centre. Show a green indicator when the app is ready offline.
- Place the blue book at the bottom right as artwork. Remove its link, button behaviour, and caption. Start at 10 degrees clockwise. On each new pointer entry, flip the tilt between 10 degrees clockwise and 10 degrees anticlockwise.
- Place the two source links just below the book. Keep **Recall wording on Sporcle** pointed at `https://therulesguide.com/`. Replace **IMO COLREGs** with **MCA IRPCS Text**, using the Maritime and Coastguard Agency text already linked in the project README.
- Animate speech bubble text as if it is being typed whenever the bubble is drawn. Grow the bubble with the typed text. Keep the existing per-session greeting selection and last-visit behaviour.

## Rule list and progress controls

- Select a rule directly by its row. Give a row a disclosure control only when it has children. Remove the separate “Select Rule X” controls.
- On hover, show **Auto-Learn** or **Unlearn**, plus **Reset Mastery**, on the right of every rule or paragraph row, to the left of its mastery dot. Provide access to the controls through keyboard focus and on touch. Row actions take effect directly.
- Hovering over a row with its own wording shows that wording in a tooltip attached to the cursor. Use the row’s own text, excluding all descendant wording. Rule 3’s opening line should appear. A textless heading such as Rule 2 has no tooltip.
- Put **Unlearn All Rules** and **Reset All Mastery** at the top right. Both are red, have a warning triangle, and require a confirmation with a cancel option.
- Parent-row Auto-Learn, Unlearn and Reset Mastery affect that branch, including its descendants. Acting on 1(a) affects 1(a). Unlearn clears the relevant badges and Learn streaks. Reset Mastery clears the relevant Test ratings. Both preserve saved attempts.
- Add **Unlearn** to the Test screen for the item currently being tested. Remove that item from subsequent Test selection until it earns its badge again.

## Learn and Test

- Focus the larger training revision on **Rules 1–19**. Keep the current practical-question system for later rules, including the one-correct-Learn-answer threshold. For its existing sound-signal exercises, present the whistle sequence in writing using `·` for short and `–` for prolonged blasts in place of audio playback.
- Learn and track progress for individual sub-rules and sub-sub-rules. A heading’s own wording is also an independent Learn item. Rule 3’s opening line therefore needs its own repetitions, as do its individual definitions. A rule with no children learns its own wording directly.
- An individual recall item earns **Learned** after **five consecutive correct Learn answers**. A wrong Learn answer resets that item’s streak. Persist the progress across sessions and display a live count such as **2/5 correct answers until learned**. The parent qualifies when its own wording, if present, and all its descendants are Learned.
- A Learned item can immediately appear in Test while its siblings are still in progress. Both general Test and Test This must filter to eligible items. A correct Test answer updates mastery. Badges come from Learn repetitions or the explicit Auto-Learn action.
- Rebuild the badges from saved Learn attempts. Earlier versions recorded manual Auto Learn against the parent Rule even when a child was selected. Those legacy manual parent flags should contribute no badges to the rebuilt progress. Carry over identifiable Learn repetitions, derive per-item streaks from the evidence in saved answers, and keep the historical attempts and Test scores.
- Keep the main **Learn** button selecting the item with the lowest proficiency. Apply the existing proficiency logic to the individual item. Keep targeted Learn This and Test This available on the menu.
- Keep the Learn editor blank when it opens. Enter saves a recall attempt, a correct box turns green, and focus moves to a blank box beneath it. Shift+Enter makes a line break. Correct entries count with the reference visible. Hiding the reference or saved attempts covers the text in place, with the boxes retaining their dimensions.
- When a sub-rule earns its badge in Learn, show a brief centred, semi-transparent **Learned!** celebration with confetti, Roger on the left and a typed speech bubble saying **Nice one, shag!**, **Nice one, mush!** or **Nice one, hen!**. Make the celebration dismissible and respect reduced-motion preferences.

## Marking and verification

- In both Learn and Test, show **Mark in Real Time** and **Mark when Submitted** on opposite sides of one switch. Show its keybind and retain the existing keyboard shortcuts for practice controls.
- In the same semi-transparent controls box, add a small **Marking Settings** menu. Share the settings across Learn and Test. The defaults are capitalisation checked, punctuation checked, alternate spellings off, and Oxford commas allowed. Include toggles for those four behaviours. Allow optional Oxford commas even while other punctuation is checked. The alternate-spellings option should cover recognisable alternatives such as British and American spellings.
- Keep saved progress on the existing browser storage and site address. Preserve the installed app identity and verify that a Release publish regenerates the offline cache manifest from the final assets.
- Verify the layout at desktop and mobile dimensions, zoom, focus and shortcuts, a five-answer streak across reload, recovery from a wrong answer, independent eligibility for 1(a), Rule 3’s own wording, parent and child actions, saved-history migration, both reset confirmations, and the marking settings in both modes. Review the source diff and test locally before publishing.
