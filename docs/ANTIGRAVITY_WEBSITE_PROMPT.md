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

Use a believable product-community layout inspired by the mockup: category list, pinned release/help posts, topic list, readable discussion page, search, sorting, and a clear “New topic” action. The content should come from real stored posts. If a forum backend is outside the current build, show a well-designed “Forums are coming” state or link to a real existing discussion destination. Do not use fake users, replies, timestamps, online counts, or dead posting controls. If built now, implement account gating for posting, basic moderation/reporting, pagination, and meaningful empty, loading, and error states.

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

First inspect the repository and decide where the website should live without disrupting the WPF app or installer. Create a clearly named website project or directory with a simple local run/build workflow. Connect the download action to the GitHub release, not to a placeholder file or source ZIP. If account/forum services are not implemented in this pass, make their UI states honest and document exactly what remains. Keep generated mockups only as references unless an image is accurately labeled as concept art. Update the README with website setup instructions and a short explanation of what is live. Before claiming completion, run the site locally, inspect every page, test core controls, and check both desktop and mobile layouts.
