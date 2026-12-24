# Captain Roger Rules Training Programme

**Detailed implementation handoff for Codex in VS Code**  
**Project owner** Morgan McLucas  
**Handoff date** 24 December 2026

## Start here

Captain Roger is a training app for the International Regulations for Preventing Collisions at Sea, also called the COLREGs, IRPCS or Rules of the Road. It helps the learner write Rules 1–19 from memory, then practise applying the later Rules and Annexes through short exercises. The user wants an installable web app with the same core training experience online and offline, shareable through an ordinary web link, with local progress and free hosting.

The latest release verified in the prior conversation was revision **3** of `captain-roger-web.zip`. The current task is the subsequent **21-point revision** and the follow-up decisions in this document. The user is moving the work into a local GitHub clone with the Codex extension. Inspect that clone before starting. Its contents determine which pieces need implementing. The release revision numbers here are saved ZIP revisions. Check the actual branch and commits in Git.

Use **Current revision** and **Confirmed learning and reset rules** below as the active specification. The chronology explains the earlier user demands and what was shipped. The newest decisions govern wherever the design evolved.

### Repository and deliverable

- The app is standalone **.NET 10 Blazor WebAssembly**, with C#, Razor, CSS and a small JavaScript module. The editable project in the ZIP is `source/CaptainRoger.csproj`.
- The ZIP also contains a README and a generated `site/` directory. A GitHub Pages clone from the original setup may show `index.html`, `_framework/` and static files at the root. If that is the layout, import the latest ZIP’s `source/` once before coding. Review existing work if the clone already has source.
- Make the changes in the existing source on the user’s feature branch. It should build and test in VS Code and give the user a reviewable source diff. The published app remains an ordinary static deployment of the Release build.
- The user deferred login and account sync. Training data is device-local. The shipped implementation puts the last-visit timestamp in a cookie, session greeting state in session storage, and larger attempt records in IndexedDB. Cross-device progress sharing was an earlier interest, with account or sync proposals left for later.

## How the project reached this point

### Original trainer and training preferences

The user initially described a COLREGs trainer called **Captain Roger**. They wanted online and offline use to feel the same and wanted to avoid hosting and domain charges. A self-contained Windows Forms executable was an early implementation proposal. The user subsequently chose the downloadable, phone-capable web app, with installation from a browser and offline use after loading.

The original training design had two paths.

- **Learn** was verbatim recall for Rules **1–19**, using the wording of the user’s IRPCS/RoR fluency course. The learner could read the rule, cover it, write from memory, see wrong words marked red and review or cover previous attempts. Capitalisation, punctuation and line breaks mattered in the original marking brief. Enter was intended to submit and reveal the marking.
- **Test** used individual recall paragraphs, with a specific early exception to present **18(a)**, **18(b)** and **18(c)** as grouped blocks. In the later Rules and Annexes it used practical exercises on lights, shapes, sound signals and related knowledge. These included identifying a complete light display and drawing expected lights. Vessel type, length, activity and aspect were to be separate, button-like answer fields.
- The opening navigation was to provide a selectable catalogue of Rules and expandable paragraphs, descriptions, progress indicators, a random **Test**, and targeted **Test This** and **Learn This**. The user wanted mastery shown with **black, red, amber, yellow and green** indicators, and wanted recency to matter. The exact numerical boundaries and ages below came from the implementation.
- The first web build supported typed recall, a reference and attempts, practical multiple choice, a light-placement grid, static day shapes and a playable whistle sequence for relevant questions. Learn and Test attempts were stored locally. In the published catalogue there are 45 top-level entries, Rules 1–41 and Annexes I–IV.
- The recall corpus in the existing `rules.json` follows Morgan’s Memrise course. The README documents an intentional source detail, `exonorate` in 2(a), where the MCA edition uses `exonerate`. Treat the existing text as the authored corpus. Marking tolerances are the place to handle accepted variants. The later practical question bank is already written and is a separate content area.

Original sources recorded by the project

| Purpose | Link |
| --- | --- |
| Original Rules 1–19 recall course | [IRPCS / RoR Fluency on Memrise](https://community-courses.memrise.com/community/course/6611123/irpcs-ror-fluency-incl-rules-1-19-verbatim/) |
| Current recall-practice link requested by the user | [Recall wording on Sporcle](https://therulesguide.com/) |
| MCA text recorded in the README and requested for the menu | [MCA IRPCS Text](https://assets.publishing.service.gov.uk/media/5a7ca25340f0b65b3de0a2bc/msn1781.pdf) |
| Earlier app link, retained here as project provenance | [IMO COLREGs](https://www.imo.org/en/about/conventions/pages/colreg.aspx) |

### Artwork and the first winter menu

The user developed a restrained, playful pixel-art character for the app. Captain Roger is a Royal Navy captain with a white peaked cap, gold detailing, a large white beard and a pipe. The 32×32 portrait is the sprite used in the menu. The supplied composition placed him and his speech bubble at the upper left, a blue rules book at the lower right, a dark winter Norwegian fjord behind the menu and Christmas lights along the bottom. The lights evolved into two shallow, interweaving garlands. The user also flagged an extra line at the seventh bulb in an earlier artwork pass. The bundled strip is the assembly asset to reuse.

| Supplied design | Published asset in the verified baseline | Source dimensions |
| --- | --- | --- |
| Captain Roger sprite | `menu/captain-roger-32.webp` | 32×32 |
| Blue Book Pixel Art | `menu/blue-book.png` | 48×32 |
| Winter Bg | `menu/winter-bg.webp` | 384×267 |
| Christmas Lights | `menu/christmas-lights.png` | 384×20 |

The original assembly request put the blue book at **25 degrees clockwise** and put the speech bubble beside the supplied Roger sprite. The book initially opened a separate rule-book view, with the random Test available on the opening menu. This delivered the winter design in ZIP revision 1. The next revision moved the rule list into the opening view, and the current request changes the book into passive artwork.

The user specified Roger’s lines precisely. Keep this behaviour while changing how the bubble renders.

- Choose randomly among **Y'right**, the time-appropriate greeting, and **How are ya**. The time choices are **Morning**, **Afternoon** and **Evening**, based on device-local time. The shipped boundaries are noon and 18:00.
- After at least **72 hours away**, use **Where the fuck have you been** instead. This takes priority over the ordinary random choices.
- Draw the form of address independently from **mush**, **shag** or **hen** and put it at the end of every line. The selected greeting stays stable until the app closes. Returning to the menu can redraw the same line. The shipped browser implementation also retains the line through an ordinary reload of that app session.
- The new typewriter animation changes presentation. It should use the existing greeting text and last-visit behaviour.

### Hosting and icon history

The user asked how hosting worked. The prior walkthrough recommended free static **GitHub Pages** for a public repository and an HTTPS `github.io` link. The initial workflow uploaded the contents of the generated `site/` at the Pages root, included `.nojekyll` so folders such as `_framework/` were published, and used Pages **Deploy from a branch**. Users can load that app in a browser and install it. The offline check is to wait for **Ready offline**, then reopen the installed app with connectivity disabled and start a training session.

The user then asked for a captain’s rank icon for the browser tab and installed app. They wanted the four gold bands and executive curl on transparency. An initial large WebP was a preview. The user explicitly replaced it with the native `Icon 16px.png`, an **8×16** gold-only PNG. Revision 2 used that exact artwork, centred on transparent square canvases. The browser has 16 and 32 px PNGs and the installed sizes are 180, 192 and 512 px, produced with whole-pixel scaling. Preserve the rank icon, manifest identity and browser/window title even when removing the large title from the opening view.

### First feedback round and the revision 3 baseline

This was the user’s 12-point round after trying the winter app. The table records the request and its disposition in the last shipped build.

| # | User request | Delivered or clarified |
| --- | --- | --- |
| 1 | Reduce the book tilt to about 10 degrees. | Changed to 10 degrees clockwise. |
| 2 | Put the separate rule-book contents directly on the opening page. | The opening page gained the rule catalogue and selected-rule detail panel. |
| 3 | Put Learn beside Test at the bottom and start the rule with the lowest proficiency. | Added Learn with a weakest-first choice. |
| 4 | Fix the literal “written” appearing in both input boxes. | Corrected the Razor string binding. Learn and Test start blank. |
| 5 | Press Enter to save a Learn attempt. | Enter saves a recall attempt. Shift+Enter inserts a line break. |
| 6 | Hide Rule should cover the text in place and preserve spacing. | Reference content remains in its box with a cover. |
| 7 | Restrict Test to rules that have been learned at least once. | The user clarified that general Test and Test This require the actual Learned badge. At that stage the badge was at whole-rule level. |
| 8 | Give Learn and Test controls visible keyboard shortcuts. | Added keys to action buttons, practice choices and light placement. |
| 9 | Show winter background and lights throughout Learn and Test. | Moved the scene and lights to the common layout. |
| 10 | Keep past Learn attempts in place, turn a correct attempt green, focus a blank box below, and cover prior attempts in place when hidden. | Delivered a chronological stack with fixed-size covered boxes and a new active editor after saving. |
| 11 | Award Learned automatically from successful Learn work or a successful Test. | The follow-up specified five consecutive correct Learn entries across sessions, or a manual Auto Learn, and a count toward the badge. The user withdrew the Test route to a badge. Practical rules needed one correct Learn answer. Revision 3 counted full-rule recall, and the current revision changes the unit. |
| 12 | Rename the old Memrise button to “Recall wording on Sporcle” and point it at the supplied address. | Now points to `https://therulesguide.com/`. The original corpus stayed in the app. |

Revision 3 showed Learn and Test in a shared bottom panel, with the offline status on the left and a labelled, clickable blue book on the right. It still had a large Captain Roger title, a width-limited central shell and capped rule-list height. The user’s zoomed-out installed-desktop screenshot showed substantial unused space between the panels and the Christmas lights. The automatic and manual badge code still operated on the parent rule, which is why pressing Auto Learn from 1(a) could unlock the whole of Rule 1.

The earlier verification established that a recall streak persisted through reload, the fifth correct full-rule submission unlocked Test, one correct practical Learn answer unlocked practical Test, Auto Learn worked, the editors started blank and the covers preserved spacing. Those are regression anchors. The new per-item behaviour and menus are the current implementation work.

### Move to the VS Code clone

After the 21-point discussion, the user confirmed the progression and reset decisions below. They chose to rebuild badges from actual saved Learn attempts after hearing how the historic Auto Learn records were written. They cloned the GitHub repository and want to work in the VS Code Codex extension so the project can evolve through focused source edits. The shorter handoff was made for that transition. This document replaces it as the detailed reference.

## Current revision

The numbering follows the user’s second feedback round so the implementation can be checked against the original request.

### 1. Scale and zoom

Use the available screen space for the relevant UI panels. Browser zoom-out should give the rule list and selected-rule detail more room while the type becomes smaller. Avoid the v3 effect where the complete composition shrinks into a small column in the centre. Use a fluid desktop layout, with appropriate gutters and a responsive single-column arrangement at narrower widths. Let the browser handle zoom.

### 2. Opening title

Remove the large visible **Captain Roger** heading at the top of the opening page. Keep the character and speech bubble. The document/window name and rank icon still identify the installed app.

### 3. Individual Learned progress

Practice and track the text of individual Rules, sub-rules and sub-sub-rules. For recall items, award the badge after **five consecutive correct submissions of that item**. Show a live counter in Learn, for example **2/5 correct answers until learned**. An incorrect submission starts that item’s current streak again. The parent’s Learned status is derived from all required wording in its branch, including its own wording when it has any. See the confirmed examples below.

### 4. Learned celebration

When a recall item earns its badge in Learn, show a brief centred semi-transparent box, a confetti animation and a **Learned!** message. Put Captain Roger on the left of the box and use a speech bubble saying **Nice one, shag!**, **Nice one, mush!** or **Nice one, hen!**. Trigger it on the new badge transition. Keep it dismissible, compatible with reduced motion, and out of the way of the next answer box.

### 5. Speech bubble animation

Every time a speech bubble is drawn, reveal the line as if typed and grow the bubble to fit the current revealed text. This applies to the menu greeting and the celebration. For example, on returning to the menu the text can type out again while the greeting choice stays the same for the app session. Wrap long lines on small screens.

### 6. Oxford commas

An optional Oxford comma should be accepted by default. Allow an added or omitted serial comma in the same list while the ordinary punctuation check is on. The **Allow Oxford Commas** setting controls this tolerance. The punctuation check still applies to other punctuation in its strict setting.

### 7. Subtle movement of the background

Move the winter scene very subtly as the visible page contents scroll. Keep the Christmas lights in the same place at the bottom of the viewport, above any scene movement. Keep the existing fjord and lights on the menu, Learn and Test screens.

### 8. Book artwork and individual surfaces

Remove the shared bottom panel. The book is a decorative image at the lower right, without the **Rule book** text, a link, a key action or a clickable destination. Start with a **10 degree clockwise** tilt and alternate between clockwise and anticlockwise on each new mouse entry. Leaving the image between hovers keeps the most recent tilt. Give the offline status its own small background and a green indicator when readiness is confirmed.

### 9. Bottom placement and references

Put **Learn** and **Test** in their own button surfaces at the lower left. Put the **Ready offline** status in its own box at the lower centre. Put the blue book at the lower right. Just below the book, show **Recall wording on Sporcle** and **MCA IRPCS Text**. The first uses `https://therulesguide.com/`. The second replaces the old **IMO COLREGs** link and uses the existing MCA URL listed above.

### 10. Written sound-signal questions

In the existing practical exercises, show whistle sequences in written Morse-style notation in place of sound playback. The working convention is `·` for a short blast and `–` for a prolonged blast. For the existing duration arrays, `[1, 1]` displays as `· ·`, and `[5, 5]` displays as `– –`. Keep the exercise’s choices and scoring. The player control and its shortcut are superseded in these questions.

### 11. Keep the practical overhaul separate

Prioritise the learning and Test structure for **Rules 1–19**. The user said they are unhappy with the current treatment of Rules 20 onward and will specify that redesign later. Keep the existing practical questions, exercises, and one-correct-Learn-answer badge threshold during this pass. The written whistle representation in item 10 is the specified practical content change.

### 12. Auto-Learn scope

Auto-Learn on **1(a)** awards that item only. It must leave **1(b)** through **1(e)** as they were and only derive the Rule 1 badge when all its required items qualify. The same targeting applies down the hierarchy. A parent-row action intentionally covers that parent’s branch, including its descendants and any own wording.

### 13. Reach the bottom of the viewport

The user’s screenshot was taken in the installed desktop app with the browser zoom lowered. The dense rule list, selection panel and action bar occupied a small area above a large empty part of the fjord. Give the rule list its usable vertical area and anchor the bottom controls to the band just above the fixed Christmas lights. Make the scroll area responsive to panel height and list content so long menus remain navigable.

### 14. Confirmed global actions

Put **Unlearn All Rules** next to **Reset All Mastery** at the top right of the opening page. Both buttons are red and display a warning triangle. Both require an explicit confirmation that says what will reset and offers Cancel. Unlearn All clears learned badges and Learn streaks. Reset All Mastery clears active Test ratings. Preserve saved attempts in both cases.

### 15. Row actions

On hover, reveal **Auto-Learn** or **Unlearn** according to the row’s state, alongside **Reset Mastery**. Put the actions on the right, inboard from the mastery dot. These are direct actions on the selected row or its branch. They have no warning triangle or confirmation. Make them reachable through focus and touch as well as hover, and keep row geometry stable when they appear.

### 16. Panel transparency

Try approximately **50% background opacity** on boxes. Use the background colour’s alpha so text, diagrams, shortcuts and focus outlines retain contrast. This applies to the general winter UI, the combined marking controls and the centred celebration.

### 17. Rule selection and disclosure

The rule row itself selects the rule or paragraph. Give it a distinct disclosure control when it has child rows. Rows without children have no drop-down. Remove the subordinate **Select Rule X** buttons. Selection, disclosure and the inline actions should each do their own job in the catalogue.

### 18. Wording tooltips

When the pointer hovers a Rule, sub-rule or sub-sub-rule row, place a text box near the cursor showing that row’s own wording. Use the authored text of the node itself. For instance, Rule 3 should show its introductory line. Rule 2 has no own text, so that row has no wording tooltip. A parent’s tooltip excludes its children. The box should follow the pointer and leave nearby controls usable.

### 19. Marking timing switch

In Learn and Test put **Mark in Real Time** and **Mark when Submitted** on opposite sides of one switch, with both labels visible. Give the switch a working keyboard shortcut with an on-screen indication. Live marking shows feedback while writing. Submit-only marking waits until submission. The answer is graded on submission in either setting.

### 20. Marking Settings

Place a small **Marking Settings** menu next to that switch in the same semi-transparent box. Share the preferences across Learn and Test. The working defaults for this handoff are below.

| Setting | Initial value | Behaviour |
| --- | --- | --- |
| Capitalisation | On | Check case. Turning it off ignores case for marking. |
| Punctuation | On | Check punctuation, with the Oxford-comma allowance applied independently. |
| Allow alternate spellings | Off | When enabled, accept recognised spelling equivalents such as British and American forms. Keep the expected wording visible as authored. |
| Allow Oxford Commas | On | Treat the optional serial comma as equivalent while retaining the rest of the punctuation policy. |

Apply the selected rules consistently to live and submitted marking. The earlier baseline regards paragraph line breaks as significant. The changes above address case, punctuation, and spelling without broadening the recall exercise into approximate wording. Preserve the existing handling of curly and straight quotes where appropriate.

### 21. Unlearn from Test

Add an **Unlearn** button and a displayed shortcut in Test for the current Rule or paragraph being asked. Act on that tested item. End or move past that now-ineligible question, and filter it out of further Test selections until it qualifies again. The user confirmed that Unlearn affects the badge and streak. The Test rating and attempt record stay distinct.

## Confirmed learning and reset rules

The user answered **yes** to independent Test eligibility, separate practice of a heading’s own wording, and branch scope for parent-row actions. For old saves the user chose **“Rebuild the badges”** after the parent-level Auto Learn ambiguity was explained.

### Learning items, rows and branches

A **learning item** for Rules 1–19 is the own wording of a non-empty catalogue node. A **branch** includes that node and its descendants. A row can represent an item and a branch at the same time. Give the learner a clear way to practise the parent’s own wording as an individual item when it exists. For a textless heading, offer its practiceable descendants through the existing catalogue and targeted flow.

| Example from the shipped catalogue | Learning treatment |
| --- | --- |
| **Rule 1** has no own text and five lettered paragraphs. | 1(a) through 1(e) have independent progress. Badge the group when each paragraph is Learned. If 1(a) alone is Learned, random Test and Test This for Rule 1 can ask 1(a) immediately. |
| **Rule 2** has no own wording and has 2(a) and 2(b). | Learn the two items. Rule 2 gets its aggregate state from them. The parent row has no wording tooltip. |
| **Rule 3** has its opening line and definitions. | The introductory line is an item in its own right. It can earn a badge and become Test-eligible separately. The Rule 3 group also depends on the definitions and any nested wording. |
| **3(g)** has its own wording and six nested items. | Track its own words and 3(g)(i) through 3(g)(vi) separately. A parent-row action covers the whole 3(g) branch. A child action stays within that child’s branch. |
| **Rules 4 and 5** have their own wording and no children. | Practise their own text as one item. Select the row directly, without a disclosure. |
| **18(a)**, **18(b)** and **18(c)** carry legacy grouped-prompt flags. | The historical grouped Test request explains those flags. The current item-level progression and eligibility also apply to any nested text. Any retained grouped practice or test format should respect earned items and should not block an individually earned item from Test. |
| **Rules 20 onward and the Annexes** use the practical question bank. | Keep their current scope. One fully correct practical Learn answer earns that rule’s badge. General and targeted Test then use its existing question set. |

A successful Test updates **mastery**. A sequence of successful Learn entries or an explicit Auto-Learn action establishes **Learned**. These are distinct signals. Once earned, the badge is held until Unlearn. A failed subsequent attempt can inform proficiency without revoking an already-earned badge. A correct answer in Learn can count with the reference visible, as it did in revision 3.

### Choosing what to practise and test

- **Learn** on the main menu starts the item with the lowest proficiency. The prior baseline used the weakest latest Test score for the applicable rule, then the latest Learn score when there was no Test evidence. An unpractised item started at zero for ordering, with unlearned material first at equal scores and catalogue order breaking remaining ties. Apply that principle at item level for recall. Keep targeted **Learn This** for work on a selected item or branch.
- **Test** samples among eligible items. **Test This** samples within the selected item or branch, using only eligible prompts. A partly Learned branch can be tested on its Learned items. At startup with zero eligible prompts, make the disabled state and the path to earning a badge clear.
- Keep the existing stacked-answer flow for recall. The editor uses the actual draft value and opens blank. A saved box is ordered chronologically, its grade remains visible, and the next blank box gets focus. Use **Enter** to submit and **Shift+Enter** for a newline. **Hide Rule** and **Hide attempts** cover the respective text in place and preserve dimensions. A cover toggle should not clear content or recalculate progress.

### Reset examples

| Action | Affects | Preserves |
| --- | --- | --- |
| Auto-Learn on an item row | Awards the requested item. On a parent row, awards applicable items in that branch. | Other branches and Test ratings. |
| Unlearn on an item row | Clears the appropriate item’s badge and streak. On a parent row, clears that branch. Recompute ancestor badges and eligibility. | Test ratings and saved attempts. |
| Unlearn in Test | Unlearns the active tested item and refreshes the eligible question set. | Other items, Test ratings and saved attempts. |
| Reset Mastery on a row | Clears active Test ratings for the selected item or branch. | Learn streaks, badges and saved attempts. |
| Unlearn All Rules | Applies Unlearn across the catalogue after confirmation. | Test ratings and saved attempts. |
| Reset All Mastery | Applies Reset Mastery across the catalogue after confirmation. | Learn streaks, badges and saved attempts. |

### Rebuilding from old saves

The old Auto Learn path identified the parent with both `RuleId` and `TargetId`, even when the learner acted from a selected child. Clicking 1(a) and clicking Rule 1 could both store `ruleId: "1", targetId: "1", mode: "learned"`. An old record cannot identify the original selected paragraph. Applying it wholesale would reproduce the unwanted result.

Replay identifiable Learn history at the new item scope. Use the stored target, score and answer text to establish what was actually practised. A prior complete full-rule answer can provide passage-level evidence where the saved wording establishes the result reliably. An old score or a partially written answer alone does not establish that every child passed. Use chronological ordering to determine consecutive repetitions and preserve original history and scores. Exclude ambiguous historic manual badge markers from the derived badges. Make newly written manual actions, Unlearn and mastery-reset records distinguishable so the resulting state survives reload and replay. Existing Test attempts can still contribute to mastery subject to the relevant reset. The user can Auto-Learn specific rows under the corrected behaviour.

## Code map for the receiving agent

Paths below refer to the verified ZIP’s `source/` folder. Locate their counterparts if the clone uses a different layout. Inspect the branch before editing, as a session in VS Code may already have changed some of them.

| Path | Relevant baseline behaviour |
| --- | --- |
| `Pages/Home.razor` | Opening catalogue, selected-rule panel, bottom bar, recall and practical exercise UI, Test results and source links. Learn and Test are views of the same Blazor page. |
| `Pages/Home.razor.cs` | Builds the catalogue and prompt bank, chooses sessions, scores attempts and manages focus and saved progress. The v3 badge cache is keyed on the root rule. The v3 main Learn score falls back from Test to Learn. |
| `Components/RuleRow.razor` | Renders the tree recursively. Root headings currently get disclosures and a separate “Select Rule” control. Replace the selection behaviour here and keep recursion through all supported levels. |
| `Components/RecallEditor.razor` | Overlaid marking text and a textarea, with an explicit string binding in its callers. Preserve correct typing, line breaks, scrolling, focus and a blank initial draft. |
| `Components/TrainingButton.razor` | Shows a keyboard legend and supplies `aria-keyshortcuts` and `data-shortcut`. Reuse it for new practice actions where it fits. |
| `Components/LampGrid.razor` | Static and editable light diagrams. Editable cells already have visible shortcuts. |
| `Training/Catalogue.cs` | Rules have stable IDs, own text and children. `FullText()` collects a branch’s wording, whereas `Text` supplies the exact wording of one item and its tooltip. `RecallUnits()` currently honours the Rule 18 grouping flag. |
| `Training/Progress.cs` and `Training/RuleStatus.cs` | Attempts, progression and mastery/status representation. Keep the two kinds of progress distinct as they move to the relevant item or branch. |
| `Training/RecallMarking.cs` | Existing recall comparison and wrong-word rendering. It normalises line endings and curly quotes, tracks newline tokens and has different in-progress and final comparison behaviours. Extend this path for the shared options. |
| `Training/QuestionBank.cs` | Practical questions for later rules and Annexes, including existing short/prolonged blast duration arrays. |
| `Layout/MainLayout.razor` and `wwwroot/css/app.css` | Shared winter scene and fixed lights, current layout caps, covers, answer boxes and button styling. |
| `wwwroot/training.js` | IndexedDB access, the session greeting and last-visit cookie, keyboard events and focus, offline readiness and existing signal playback. |
| `wwwroot/data/rules.json` | Authored curriculum, rule hierarchy, IDs and wording. |
| `wwwroot/index.html`, `manifest.webmanifest`, and the service-worker source files | Installation links and icons, relative base URL, app identity and offline caching. The published asset manifest comes from the build. |

The browser history store is IndexedDB **`captain-roger`**, version 1 in the shipped app, with an **`attempts`** object store. The saved attempt shape includes ID, rule ID, target ID, date, mode, score, assistance flag and answer text. Modes in the baseline are `learn`, `test`, `learned` and `unlearned`. Keep values readable across the update and use the same site origin for continuity. A new preference or reset format should have a clear interpretation when older records lack it.

The session greeting uses `captain-roger-last-visit` for the persistent timestamp and `captain-roger-greeting` for tab-session text. The install manifest uses `id: "./"`, `start_url: "./"` and standalone display. The relative base URL also lets Pages serve the app under its repository path.

### Baseline mastery policy

The user asked for a recency-sensitive colour system. These are the **currently implemented** thresholds in `Mastery.Of`, in order of application. They provide compatibility guidance if the branch needs to restructure scoring.

| Colour | Label | Baseline evidence |
| --- | --- | --- |
| Black | Untested | There is no active Test result. |
| Red | Needs work | The latest score is below 70%. |
| Amber | Needs review | A score of 70–99%, or a result at least 30 days old, after applying Red above. |
| Yellow | Passed | A 100% result that was assisted or is at least 14 days old, after applying earlier cases. A partly tested group can also use Yellow. |
| Green | Fresh pass | A 100% unassisted result from fewer than 14 days ago. |

The previous group status took the weakest relevant mastery and reported tested coverage and last-tested date. Preserve useful item and group feedback when deriving the new tree state. Reset Mastery should affect active evidence for the relevant scope, so a stale rating does not reappear after reload. Save-history inspection can still show the underlying attempts.

### Existing keyboard conventions

| Control | Shortcut in revision 3 |
| --- | --- |
| Return to the main menu | Escape |
| Save recall or check an answer | Enter |
| Insert a newline | Shift+Enter |
| Cover or uncover reference | Alt+R |
| Cover or uncover attempts | Alt+H |
| Test marking timing | Alt+L |
| Show or hide the answer | Alt+A |
| Next question | Alt+N |
| Practice source links | Alt+W and Alt+I |
| Practical choices and editable light cells | Displayed number or symbol keys |
| Light palette | Shift plus the colour’s displayed initial |

Retain these where the controls still exist, especially input handling. The sound button previously used Alt+P. The new written signal replaces that control. Assign clear keys to the new practice controls and show them on the controls. Treat focus, disabled buttons, typing and native input shortcuts deliberately.

## Verification to run in the clone

Use examples that cover both current behaviour and v3 progress. A small isolated browser fixture is useful for migrations or resets. The actual saved learning history is the user’s training data.

### Learning, mastery and migration

1. Start a fresh profile and inspect the empty Test pool. Complete, in separate attempts, a wrong entry, a run of correct entries, an incorrect retry to reset the streak, and five consecutive correct entries. Repeat part of the final streak after reload. Verify the count during practice, the green saved boxes, one celebration at the correct transition and the blank active editor below the stack.
2. Earn only **1(a)**. Check that its badge is independent, its siblings did not become Learned, and both random Test and Test This for the Rule 1 branch can ask that earned item. Complete the other four items and check the parent’s derived badge. Unlearn one item during Test and check the resulting queue, badge, streak and retained rating.
3. Exercise Rule 3’s opening wording, a definition and a nested 3(g) item separately. Check Rule 2 as a branch without its own wording and Rules 4 or 5 as entries without children. Exercise the Rule 18 grouping case and inspect the generated Test eligibility.
4. Save fixture records from the v3 schema with target-specific Learn attempts, old whole-rule Learn records, Test scores and an ambiguous legacy parent Auto Learn. Load the new app. Verify that the derived badges reflect proven repetitions, that history is visible, and that the old parent flag cannot grant badges to siblings. Reopen after a new manual action to check replay.
5. Exercise a row-level Auto-Learn, Unlearn and Reset Mastery on a leaf, then on a parent with descendants. Use separate Test and Learn evidence to check which state each action changes. Verify both global dialogs with Cancel and with confirmation. Verify that later practical material still badges after one correct Learn answer and that its whistle signal is legible as dots and dashes.

### Marking and interaction

6. Check a reference with an optional Oxford comma in both serial-comma forms under the default settings. Toggle that option and check the strict result. Try a non-optional punctuation error, a case-only mismatch, a recognised spelling variant and an actual wrong word. Exercise the controls in Learn and Test and confirm shared preferences and coherent final grading.
7. Switch between **Mark in Real Time** and **Mark when Submitted**. Verify the rendered hint on each control and the timing of the red error feedback. Check Enter, Shift+Enter and the displayed action keys. Verify that showing or hiding the reference or saved attempts doesn’t shift their boxes.
8. Inspect the menu at desktop size, zoomed out and at a narrower touch width. Check the rule-list height and bottom band, both fixed lights and subtle background movement, and the 50% surface treatment. Hover a row with own text and one without it, and check row action access by mouse and focus. Repeatedly move onto the book to check both tilt directions, and check its link-free click area. Verify both source links, the removed display title and the installed/tab icon.

### Build and distribution

9. Build the actual source tree. Check that the generated site includes the new resources, manifest and matching offline hashes, and that `index.html` serves at the published root. On a served Release build, wait for **Ready offline**, then relaunch and start a training session without connectivity. Verify that the normal site origin can still read its existing progress. Distinguish a local preview check from a successful installed/offline check when reporting verification.

## Local workflow and publishing

Open the actual clone in VS Code and inspect the branch and outstanding changes. If it contains only the published site, copy in `source/` from the last verified ZIP before starting the feature work. With a .NET 10 SDK, the commands from the repository root are as follows.

```powershell
git status
dotnet --list-sdks
dotnet run --project .\source\CaptainRoger.csproj
```

Open the development address printed in the terminal for UI testing. Once the source diff and checks are ready, publish the Release output.

```powershell
dotnet publish .\source\CaptainRoger.csproj -c Release -o .\artifacts\publish
```

The deployable folder is `artifacts/publish/wwwroot/`. A Release publish updates fingerprints and the offline asset manifest together. Serve that folder through a local HTTP server for a cache check before putting it on the internet. For a local check with Python installed, run the following from the repository root and open `http://127.0.0.1:8080/`.

```powershell
py -m http.server 8080 --bind 127.0.0.1 --directory .\artifacts\publish\wwwroot
```

If using the existing branch-based Pages setup, the publish root should contain `index.html`, the generated `_framework/` directory, the service worker and the other published assets together, with its `.nojekyll` marker. Keep generated bytes consistent with the asset manifest. GitHub Actions was suggested as the repeatable next step, running the same Release publish and uploading its `wwwroot` to Pages after a merge to the designated branch. That setup is a separate publishing choice. The current feature task is a local source change and verification in VS Code.

### Starting prompt for VS Code Codex

> Read this brief in the repository. Inspect the current Blazor source and existing Git changes, then implement the 21-point revision and the confirmed badge and reset rules. Rebuild Learned badges from identifiable saved Learn practice, keep the focus on Rules 1–19, and carry the present visual assets forward. Work on the feature branch, run the relevant local checks and show me the diff and what you verified before publishing.
