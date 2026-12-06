# Kinetix website brief for Antigravity

Build the public Kinetix website. Kinetix is a real Windows 10 customization desktop app, currently a beta, built with WPF and .NET 10. The site should explain the product clearly, show the app, give people the real installer, and provide a coherent foundation for a mod gallery, forums, and accounts. Make it feel like a carefully designed software product, not a generic AI landing page. Use this brief together with the actual repository; inspect the code and README before making product claims.

## Source of truth and visual references

- Repository: https://github.com/SyzygySoftwareEngineering/Kinetix
- Current release: https://github.com/SyzygySoftwareEngineering/Kinetix/releases/tag/v0.1.0-beta.1
- Direct Windows installer: https://github.com/SyzygySoftwareEngineering/Kinetix/releases/latest/download/Kinetix-Setup.exe
- Local mockup folder: `C:\Users\lordw\OneDrive\Dokumente\ChatGPT\Kinetix\docs\mockups\`
- Public mockup folder: https://github.com/SyzygySoftwareEngineering/Kinetix/tree/main/docs/mockups
- Actual desktop app colors: `src/Kinetix.App/Themes/Colors.xaml`
- Use the current brand asset: `src/Kinetix.App/Resources/Brand/kinetix-logo.png` (or `kinetix-app.ico` for a favicon). The old `kinetix-logo.svg` is an earlier blue mark and is not the current visual direction. Check the asset against the mockups before using it.

| Page | Image in `docs/mockups/` | Public reference |
| --- | --- | --- |
| Kinetix home | `kinetix-home.png` | https://github.com/SyzygySoftwareEngineering/Kinetix/blob/main/docs/mockups/kinetix-home.png |
| Download | `download.png` | https://github.com/SyzygySoftwareEngineering/Kinetix/blob/main/docs/mockups/download.png |
| Forums | `forums.png` | https://github.com/SyzygySoftwareEngineering/Kinetix/blob/main/docs/mockups/forums.png |
| Mod Gallery | `mod-gallery.png` | https://github.com/SyzygySoftwareEngineering/Kinetix/blob/main/docs/mockups/mod-gallery.png |
| About | `about.png` | https://github.com/SyzygySoftwareEngineering/Kinetix/blob/main/docs/mockups/about.png |
| Sign in | `sign-in.png` | https://github.com/SyzygySoftwareEngineering/Kinetix/blob/main/docs/mockups/sign-in.png |
| Create account | `create-account.png` | https://github.com/SyzygySoftwareEngineering/Kinetix/blob/main/docs/mockups/create-account.png |

These seven images are **design concepts**, not screenshots of a running website. Their community activity, figures, dates, and some feature claims are illustrative. Use their visual hierarchy and page ideas, but replace invented content with facts from the repo. For product imagery, use real app screenshots where possible; avoid presenting a generated mockup as the current app interface.

## Direction

The site should look premium, restrained, industrial, and believable. Use charcoal and dark gray surfaces, subtle borders, off-white type, and the same muted sage green as the desktop app. The palette from `Colors.xaml`:

- Page background `#191919`; alternate dark section around `#222222`.
- Cards/surfaces `#292929`; hover `#333333`; borders `#404040`.
- Accent `#9CB98B`; hover `#B0C89F`; pressed `#79946B`.
- Primary text `#F2F2F2`; secondary `#B8B8B8`; muted `#999999`.

Use a modern, readable sans-serif such as Inter. Keep type sizes disciplined: a strong but compact hero, clear section headings, quiet labels, and comfortable body text. Use a consistent 8px spacing scale and a centered content width around 1180–1240px. A real desktop viewport around 1440×900 should show the header, hero, primary action, and a meaningful glimpse of the product. Give the app visual room, but do not make a giant empty hero. Rounded corners should be subtle (roughly 8–12px). Use restrained depth, thin rules, precise alignment, and a few small green highlights. Avoid heavy gradients, glowing blobs, fake glass, random decorative shapes, repeated stock icons, huge empty gaps, and exaggerated marketing language.

The visual theme should carry across all pages. The logo, top navigation, buttons, input styles, card borders, footer, and interaction states must feel like the same product. The desktop app uses green active switch pills; keep that same accent language in web controls. Use the actual Kinetix logo, proportioned cleanly with enough clear space. Do not invent a different K mark for each page.

## Global site shell

Top navigation, in this order: **Kinetix**, **Mod Gallery**, **Forums**, **Download**, **About**. A visible **Sign in** action or profile avatar belongs at the right edge, beside a clear Download action where space allows. Kinetix is the home page. Show the active tab with a deliberate treatment, such as a small green line or quiet accent text. Keep the header compact, around 68–72px on desktop, sticky only if it helps navigation.

The account menu should be a useful control, not a static card: profile, account settings, and sign out when signed in. The signed-out state should offer Sign in and Create account. Build proper focus, hover, pressed, disabled, loading, error, and success states for interactive components. Mobile navigation needs an intentional compact menu; cards should stack cleanly and buttons should remain easy to tap.

Footer: concise product description, page links, GitHub repository, releases/download link, and honest beta/version information. Add legal/privacy links only if those pages exist and have real content. No invented social accounts or contact addresses.

## Kinetix home

Tell the story in a clear order: what it is, what it looks like, what people can do, how it works, then download. Suggested hero: **Make Windows yours.** Supporting copy should say that Kinetix is a Windows 10 customization app with a curated set of built-in mods that explain changes and support reverting them. Primary CTA: **Download for Windows**. Secondary CTA: **Explore mods**.

Feature a real desktop app screenshot in a tasteful product frame. The old overview design has system status, mod cards, installed mods, update notices, and a profile area; the current source is the authority for what the screenshot should show. Avoid a giant fictitious dashboard with fake metrics. A short “How it works” section can use three concrete steps: browse a mod, review what it changes, apply it and revert if needed. Follow with a compact preview of the actual built-in mods and a small beta note. End with a clear download CTA.

The motion language should echo the app: purposeful fade/slide entrances and skeleton cards while real data loads. Do not make a page-wide startup animation that delays navigation.

## Download

This must be the most immediately useful page. Place a prominent **Download Kinetix for Windows** button above the fold, pointing to the direct installer URL above. Show the latest verified release version and link to release notes. The supported target is **64-bit Windows 10 version 22H2**. Explain that setup installs for the current user, adds a Start menu shortcut and uninstaller, and offers an optional desktop shortcut. The current beta installer is **not code signed**; include a calm, accurate note so users know what to expect from Windows. The desktop app's in-app update delivery is not configured yet, so direct people to install newer releases manually. If a SHA-256 asset or checksum exists in the release, show it and explain how to verify it. Make no claims of a signed installer, automatic updates, universal Windows support, or security certification.

If the site needs an update notification, use a small release notice linking to the real release; do not imply the website can update the installed app by itself. Keep system requirements and installation steps scannable.

## Mod Gallery

Show the actual built-in catalog first: **Transparent Taskbar**, **Taskbar Clock Seconds**, **Explorer Extensions & Hidden Files**, **Disable Windows Tips & Suggestions**, **Active Title Bar Accent**, and **Floating Dock**. Their current author is **Kinetix Core**. Read `src/Kinetix.Infrastructure/Services/Tier1ModCatalogService.cs` for descriptions, categories, compatibility, and the specific changes each one makes. Build searchable, filterable cards and real detail views: title, author, summary, category, what it changes, requirements, version when known, and a link or instruction for opening the mod in the desktop app. Use relevant, consistent thumbnails or simple illustrations that fit the app's visual style; no random neon art or distorted Windows UI.

Do not fabricate ratings, review counts, install counts, community mods, or author profiles. If ratings or community submissions become real website features, store and display real data and provide moderation and reporting before opening submissions. The desktop app currently stores local ratings/reports on a user's computer; these are not website-wide ratings.

## Forums

Use a believable product-community layout inspired by the mockup: category list, pinned release/help posts, topic list, readable discussion page, search, and sorting. The content should come from real stored posts. Show a “New topic” action only when posting works. If a forum backend is outside the current build, show a concise “Forums are coming” state and link to a real existing discussion destination. Do not use fake users, replies, timestamps, online counts, or dead posting controls. If built now, implement account gating for posting, basic moderation/reporting, pagination, and meaningful empty, loading, and error states.

## About

Explain the product mission in plain language: make useful Windows 10 customization approachable and reversible. Present the project honestly as a beta. Show the current capabilities and current limits from the README, plus a small “What's next” section clearly marked as plans, not shipped features. Link to the public repository and releases. Do not invent a team, founding story, timeline, user totals, or press quotes.

## Sign in, create account, and profile

Use the two account mockups as a starting point for clean, compact pages with the Kinetix brand, one clear form column, useful validation, password visibility toggle, and good keyboard support. Keep the site header or a compact brand header; no desktop-app sidebar on the web login pages. Account/profile must be a working flow if shown as available: sign up, sign in, sign out, session handling, and profile settings. Add password reset only when it is implemented. If web accounts are not ready, show an honest early-access state and keep “Sign in” from leading to a dead form.

Important product boundary: the desktop app currently has **local accounts**. A new website account is a separate system until real account linking/sync exists. Do not claim that signing into the website synchronizes desktop mods, ratings, or settings. If a shared account is planned, label it as future work.

## Interaction and quality bar

- All navigation and visible CTAs must work. Search and filters should actually change results; selected filters must be clear and resettable. Empty results should explain what happened.
- Keep motion subtle: approximately 150–250ms for hover, menus, dialogs, and card transitions. Use skeletons for data-bearing sections. Respect `prefers-reduced-motion`.
- Support keyboard navigation, visible focus rings, semantic headings, descriptive labels, adequate contrast, and responsive layouts from phone to large desktop.
- Images should be optimized and sized correctly. Avoid blurry mockups, oversized screenshots, layout shifts, and text baked into images where real HTML text belongs.
- Build reusable components and design tokens, but do not overbuild an elaborate framework for a small site. Keep source human-readable and easy to maintain.
- Verify the pages at a realistic desktop size and narrow mobile width, including navigation, form errors, download links, card grids, and empty states.

## Implementation and handoff

The website now exists in `website/` and is running locally at `http://localhost:5173/`. Refine this implementation; preserve the parts that already work. Do not restart the site from scratch or disrupt the WPF app or installer. Connect the download action to the GitHub release, not to a placeholder file or source ZIP. If account/forum services are not implemented in this pass, make their UI states honest and document exactly what remains. Keep generated mockups only as references unless an image is accurately labeled as concept art. Update the README with website setup instructions and a short explanation of what is live. Before claiming completion, run the site locally, inspect every page, test core controls, and check both desktop and mobile layouts.

## Live website review and refinement request (6 December 2026)

I reviewed the running site at `http://localhost:5173/` on a desktop-sized viewport and at 390×844 mobile size. This is a refinement brief for **the existing `website/` code**. Search and its empty state work; the palette, navigation, responsive menu, and primary download button form a good base. Keep that clarity. The issues below are about user confidence, hierarchy, and motion, not a call for a new visual theme.

### The feeling to design for

In the first five seconds, a visitor should understand: “This lets me customize Windows 10, I can see what changes, and I can undo supported changes.” After twenty seconds, they should have seen the actual app, one or two convincing mod examples, and a trustworthy path to download it. In the gallery, they should feel curious and in control. On Download, they should feel informed and reassured, not alarmed. In Forums and Account, they should never feel tricked into a feature that is not open yet. Aim for confidence, craft, and a little delight from responsive details. Avoid the repetitive card-and-disclaimer rhythm that makes every section feel equally important.

### Priority 1: fix the false affordances and release data

1. **Account pages:** The current Sign in and Create account screens show active email/password forms and submit buttons while their own notices say web accounts are closed. Entering credentials only produces a “not enabled” message. That feels broken and needlessly asks people to type passwords. Until a real account backend exists, replace the forms with a compact, attractive account status page: “Web accounts are coming,” why they matter, what works now, and a Download action. Remove “Sign in” and “Create account” as active-looking header actions, or label them “Account (coming soon)” and point to the status page. When real auth is ready, restore the polished forms and implement real sessions, errors, and profile settings. Do not build a pretend waitlist unless it actually stores subscriptions and explains consent.
2. **Forums:** The page says the forum is not live, but puts a “New topic” button in the main hero. It opens another explanation modal. Replace it with a direct “Discuss on GitHub” or “Suggest a mod” link while posting is unavailable. The top warning, sidebar help box, and bottom community-status box repeat the same message; keep one concise status notice and use the recovered space for the actual official guides. Consider calling this page “Community & Help” or “Guides” until a true forum exists, while preserving the promised Forums destination in navigation if desired.
3. **Download checksum:** The page displays a fixed SHA-256 from a local build while the download button points to `/releases/latest/download/...`. A newer release would silently make the displayed hash wrong. Tie version, installer URL, release notes, and checksum to the **same pinned release**, or fetch verified release metadata together. If the matching checksum cannot be verified from the published release asset, hide the exact digest and link to the release's checksum asset instead. Make this reliable before polishing the card.

### Priority 2: improve what visitors see and read

- **Home hero:** Keep “Make Windows yours.” and the strong two-column composition. Rewrite the first paragraph in product language. “WPF,” “.NET 10,” “HKCU,” “Win32,” and “SQLite” belong in a technical details area, not the first explanation. Show a real screenshot of the current desktop app if available. The current interactive app-shaped preview looks polished, but it can be mistaken for the actual desktop UI. Keep its explicit “Interactive UI preview” label and make the distinction clearer, or pair it with a real screenshot. Its toggle switches must remain clearly a website demo and never imply they changed the visitor's Windows settings.
- **Gallery:** Search, category filters, sort, URL query, and no-results feedback are useful; keep them. The six cards have very similar dark illustrations, so visitors have to read a lot to understand each mod. Give each mod a distinct, accurate visual cue that demonstrates the **effect** (for example a taskbar treatment or File Explorer file-extension example). Use the same illustration grammar and restrained colors; do not make six unrelated posters. Lead with the benefit and one-line effect, then author/version and a clear “View details” action. Move “Reversible,” “Live refresh,” and option counts to a quieter metadata row. The first mobile card should show its title and purpose near the first screenful, without making visitors scroll through a large intro and filter block first.
- **Mod detail:** The mobile top card currently leads with a large illustration and a paragraph containing raw registry identifiers. Start with the mod name, a plain-language effect, compatibility, and the download/open-in-app path; put exact registry paths in the disclosure section below. The detail page lists some mods as Windows 10/11 compatible even though the **Kinetix installer targets Windows 10 22H2**. Explain that distinction clearly and avoid giving a Windows 11 visitor the impression that the app itself is supported there.
- **Download:** The primary button is easy to find. The right-hand “Before you install” column gives three warning cards nearly the same visual weight as the download itself, which can make the product feel risky before visitors know what it does. Keep the unsigned-installer and manual-update facts, but group them as a calm “Beta notes” section beneath the primary download block. Put the simple install steps first; keep checksum verification available without making the top of the page feel like a troubleshooting guide. Do not hide material beta limits.
- **About:** The page is accurate but reads like a technical audit. Open with one short, human paragraph about why Kinetix exists, then show three principles with a concrete example for each. Keep current capabilities and limits, but shorten repeated explanations. Move the detailed stack (Argon2id, DPAPI, SQLite, Serilog, Inno Setup) into a clearly labeled technical section lower on the page or an expandable area for interested visitors.
- **Global rhythm:** The site has many similarly sized gray cards and repeated small green badges. Make hierarchy more deliberate: one strong focal area per section, varied section shapes, more breathing room between sections, and fewer badges competing with headings. Keep green for actions and meaningful status, not every decorative detail. Increase the readability of muted body text where it gets too faint. The footer can be shorter; it currently restates the beta status and project description already covered above.
- **Mobile:** The menu is clear. On 390px, the gallery intro, count, search, sort, and filter chips take most of the first viewport. Condense the introduction, make filter controls easy to scan, and put the first mod higher. The create-account page currently spans several screens even though registration is closed; the account-status revision should remove that friction. Check long mod names, horizontal overflow, text truncation, and tap targets across all pages.

### Priority 3: motion that rewards scrolling

Add the requested **scroll-down appearing animation** to sections and card groups. It should make the page feel responsive as content enters view, never delay reading or trap content.

- Reveal a section once as it enters the viewport: opacity `0 → 1` and translateY roughly `18–24px → 0` over `450–650ms` with an ease-out curve such as `cubic-bezier(0.22, 1, 0.36, 1)`. For mobile, use a smaller shift around 12–16px. Start when about 10–15% is visible or the section is within the lower 8% of the viewport.
- Stagger sibling cards by only `50–80ms` each, capped around `250ms` total. Headings should reveal first; cards follow in reading order. Do not animate every paragraph or tiny badge separately.
- Use `IntersectionObserver`, remove observation after the first reveal, and avoid reanimating on small scroll reversals. Keep initial hero content immediately readable; a brief 150–250ms entrance on first load is enough.
- Progressive enhancement matters: content must be visible if JavaScript does not run, and it must be immediately visible under `prefers-reduced-motion: reduce`. Do not leave keyboard-focusable links invisible while their parent is waiting to reveal. Avoid layout shifts: animate `opacity` and `transform`, not height or margin.
- Give buttons, menu, filters, and mod cards subtle feedback: about 150–200ms color/border change, at most 2–3px card lift, and clear pressed state. Avoid parallax, scroll-jacking, looping glow, large zoom, blur, or motion that competes with the text.
- Skeletons are useful only for genuinely loading data. The current static built-in catalog should not show a fake loading delay. Route changes should remain quick and should restore scroll position appropriately.

### How to verify the refinement

At 1440×900, verify that the home hero, primary action, and meaningful app visual fit together above the fold. At 390×844, verify that the menu works, the home CTA is visible, the gallery shows a useful first mod quickly, and no text or cards overflow. Test search/filter reset and empty states, forum guide links, account-status navigation, actual installer URL, checksum/version pairing, focus and keyboard navigation, scroll reveals, and reduced-motion behavior. Compare screenshots of all seven pages with the references in `docs/mockups/`, then keep what serves the real product and discard illustrative fiction. If you use Mirofish to simulate visitor reactions, treat it as a source of ideas and validate any proposed change against the real UI and user flow.

## Next milestone: release-ready Kinetix (user request, 6 December 2026)

The user now asks to complete the remaining release-readiness work, not only the website. Work in the existing repository. The website has been revised since the review above: it now has `website/src/components/Reveal.tsx`, a compact `/account` status route, and a pinned `v0.1.0-beta.1` installer and checksum pairing in `website/src/data/release.ts`. Reinspect the latest code before changing it; do not reintroduce the old false account forms, fake loading, or `/latest` installer/checksum mismatch. On 6 December, `dotnet test Kinetix.sln --no-restore` passed all 14 tests and `npm run build` in `website/` passed. Those checks do **not** substitute for a clean-machine test.

### A. Finish and verify the website

- Confirm the current site actually displays the intended scroll reveals on Home, Gallery, Forums/Help, Download, and About. Test normal motion and `prefers-reduced-motion`, keyboard focus on content below the fold, refresh with JavaScript unavailable where practical, and route changes. Fix any invisible or delayed content. Keep hero content visible immediately.
- Check desktop 1440×900 and mobile 390×844 screenshots of every route. Verify no horizontal overflow, clipped controls, unreadable muted text, or overly tall blocks before the first useful action. Recheck all links, gallery search/filter/sort/empty states, account status, forum guide links, and download flow.
- Keep `website/src/data/release.ts` tied to one published tag. Verify the actual installer bytes and published `.sha256` asset agree before calling the checksum verified. If a new release is made, update version, date, installer size, URL, release notes, and checksum together. Do not have a fixed digest beside a moving `/latest` download link.
- Add one real screenshot of the current desktop app when a capture can be obtained; label the interactive website preview as a demo. Keep the product story understandable without reading WPF/Win32/registry terms.

### B. Make desktop update checking real and safe

- The app currently registers `UnconfiguredUpdateFeedProvider` in `src/Kinetix.App/App.xaml.cs`. `UpdateService` in `src/Kinetix.Infrastructure/Services/MockUpdateService.cs` still downloads and applies only a simulated package, and `UpdatesViewModel`/`UpdateRestartViewModel` still use demo wording. Replace the production path with a GitHub Releases feed for `SyzygySoftwareEngineering/Kinetix`; keep the mock provider only for explicit dev/test mode.
- Use one authoritative app version from build metadata rather than `UpdateService.CurrentAppVersion = "0.1.0-beta"` while the published tag is `v0.1.0-beta.1`. Compare semantic versions correctly, including prerelease precedence. Handle no release, rate limits, offline use, malformed metadata, missing installer, and older releases without showing a false update.
- An available update should create a clear green update action in the existing app UI and a useful notification. Show release notes, version, file size, and source. Do not silently install or close the app. Preserve the existing style and the user's notification animation language.
- The safest first production flow is **Check → show verified release → open the exact tagged GitHub release or installer URL for manual installation**. Do not run downloaded executables automatically. If in-app downloading is implemented, stream into a temporary file, require a trusted checksum from the same tagged release, verify SHA-256, reject mismatches, and only then offer a deliberate install action. Remove the simulated restart/success claim from the production path. Never mark the app “up to date” until the installed build actually changes.
- Add meaningful tests around version comparison, feed parsing, missing or mismatched checksum, offline/error states, and no-update behavior. Keep update UI responsive and cancellable. Document exactly which update steps remain manual.

### C. Test installer and rollback on a clean Windows 10 environment

- Use an isolated, disposable Windows 10 22H2 x64 VM or equivalent clean test machine. If none is available, prepare a reproducible test plan and clearly mark this gate **not run**; do not claim clean-machine validation from the developer PC or unit tests.
- Install the exact public `v0.1.0-beta.1` installer as a normal user. Check the Start menu shortcut, optional desktop shortcut, uninstaller, first launch, settings location, and whether the app runs without the .NET SDK. Capture installer source/tag, SHA-256, Windows build, and results.
- For all six built-in mods, record the starting Windows state; install/enable; confirm the visible effect or exact setting change; disable/remove; verify the original state returns. Repeat after app restart. Include failure/denied-operation and interrupted-apply recovery where safely reproducible. Test Safe Mode recovery and uninstall with active mods. Do not use a primary personal Windows installation for destructive scenarios.
- Record pass/fail evidence in `docs/RELEASE_VALIDATION.md`, including steps, expected and actual results, screenshots or logs where helpful, and any unresolved issues. Fix failures, rerun the affected tests, and only then call the release validated.

### D. Prepare code signing and the next release

- Review the Inno Setup build in `installer/` and `scripts/build-installer.ps1`. Make signing an **optional, documented release step** that signs the app/installer with a real publisher identity when credentials are available, then verifies the signature and artifact hash before upload. Never commit signing keys, certificates, passwords, or tokens. Do not create a self-signed certificate and claim it solves SmartScreen trust.
- Code signing requires a legitimate signing service/certificate and publisher setup; if those are unavailable, leave the current installer accurately labeled unsigned and document the exact external setup needed. Signing can improve publisher identity but does not guarantee immediate SmartScreen reputation.
- Automate repeatable build, tests, installer generation, hash generation, and release-asset checks where possible. Do not publish a new public release until the clean-machine gate and artifact verification pass. Keep the website download metadata pinned to that release. Update README and release notes with shipped behavior, manual-update limits, supported Windows target, and known issues.

### Delivery standard

Complete the work that can be done in this workspace, with code and tests, not just another mockup or plan. Be explicit about blocked external steps (for example: no clean VM, signing identity, or publisher credentials). Do not label those as done. Return a short checklist of shipped changes, test results, and remaining gates. Preserve the existing website and app design language; avoid broad rewrites unrelated to release readiness.
