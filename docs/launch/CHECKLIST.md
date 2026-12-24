# From today to release

As of 2026-12-24. Valve's pages were opened today; quoted rules can change. This is not legal or tax advice. **Free until the fee:** steps 1 to 4 cost nothing. The first money is the 100 US dollars in step 5.

## What blocks a sale today

1. **Origin of the owner's recordings, voices and three monsters is not shown.** 6 pieces of music, 63 effects, 15 voice files, DEEPMAW, FERROX and SKRITCH have no source or licence on file (`docs/RIGHTS.md`). For the recordings there is only the sentence that the owner says they may be used commercially.
2. **No result from a real graphics card, Windows PC or Mac** for this version. Four Windows files were sent to the owner; no answer to them was found in the repository. Speed, sound by ear and a real gamepad are unknown.
3. **Children can be eaten** (CONTENT_ANSWERS.md). Decide before the survey.
4. **The AI answer cannot be completed** until number 1 is answered.
5. **The name** has not been searched as a trademark.
6. **Known faults of play** (`docs/PLAYTEST_PORT.md`, round 3): in Free Play nobody can lose; growth stands still between the worlds. Later log entries report repairs to other points (gull, map in space, sign in chapter 4); no new play round has confirmed them.
7. **No store pictures, logo, capsules or trailer.** Version number still 0.1.0.

## Step by step

| # | Who | What | Cost | Time |
|---|---|---|---|---|
| 1 | Owner | **Find the papers.** For each group in `docs/RIGHTS.md` section 4: shop or service, account and plan, date, licence text or receipt; for music also whether players may show it in videos. Begin with 6 music pieces, then voices, then the monsters | 0 | hours to days. What cannot be shown is replaced (step 3) |
| 2 | Owner | **Try the game on a real Windows PC.** `Speed test.cmd` (five to six minutes), then an evening of play, with a gamepad, listening. Ask two or three friends with other graphics cards (NVIDIA, AMD, Intel, a laptop) | 0 | an evening each |
| 3 | AI session | Repairs from step 2; children out of the crowd if wanted; "New music" and free effects instead of recordings without papers; credit gaps in `docs/RIGHTS.md` no. 4 to 10 | 0 | hours of work; owner tests again |
| 4 | Owner | **Search the name** in the class for games: [US register](https://www.uspto.gov/trademarks/search), [EU register](https://euipo.europa.eu/eSearch/) (did not open from our machine), the register at home, and Steam's own search. No hit is no guarantee; a lawyer costs money | 0 | an hour |
| 5 | Owner | **Sign up** with [Steam Direct](https://partner.steamgames.com/steamdirect): legal name (no alias), bank account in exactly that name, tax questions, identity papers. Then the fee: [100 US dollars for each game](https://partner.steamgames.com/doc/gettingstarted/appfee), not refundable; paid back after 1,000 dollars of adjusted gross revenue. Steam wallet money is not accepted | **100 USD** | Valve: "between 15-30 days"; the [onboarding page](https://partner.steamgames.com/doc/gettingstarted/onboarding) says tax checks "may take up to 30 days" |
| 6 | Owner | **Tax:** outside the US, 0 to 30 % may be withheld on US income; a treaty rate has to be claimed with a tax number ([tax page](https://partner.steamgames.com/doc/finance/taxfaq)). Ask the local tax office whether a business must be registered: not checked here | 0 to Valve; adviser extra | before step 5 is best |
| 7 | AI prepares, owner enters | **Store page:** texts (STORE_PAGE.md), pictures and trailer (SHOTS.md), [content survey](https://partner.steamgames.com/doc/gettingstarted/contentsurvey), requirements from step 2 | 0 | a few days |
| 8 | Owner | **Price:** at least the 0.99 dollar level; Valve checks a price in one or two business days. A launch discount can be set; no other discount in the first 30 days ([pricing](https://partner.steamgames.com/doc/store/pricing)) | 0 | |
| 9 | Owner | **Send the page for review.** Usually 3 to 5 business days; send it at least 7 business days early ([review](https://partner.steamgames.com/doc/store/review_process)) | 0 | 1 to 2 weeks |
| 10 | Owner | **"Coming soon" public for at least two weeks** ([rule](https://partner.steamgames.com/doc/store/coming_soon)). Longer is allowed and gathers wishlists | 0 | 14 days or more |
| 11 | Owner, AI helps | **Upload the build** with Valve's free tools ([uploading](https://partner.steamgames.com/doc/sdk/uploading)): the Windows folder, not the zip. Install it from Steam on a PC that never had the game, start it without internet | 0 | a day |
| 12 | Owner | **Build review,** possible only after the page was sent in; 1 to 5 days ([releasing](https://partner.steamgames.com/doc/store/releasing)) | 0 | plan a week |
| 13 | Owner | **Press "Release App".** Approved games do not release themselves. For the first games also: 21 days between fee and release | 0 | |

**Earliest date:** if every paper were ready and the fee paid today, the identity check (up to 30 days), page review and two weeks "coming soon" add up to about **six to eight weeks** when done one after the other. That is our sum, not a promise by Valve. Steps 1 to 4 come first and are the uncertain part.

**After sales:** money comes by the 30th of the following month and may be held back until 100 dollars are reached ([payments](https://partner.steamgames.com/doc/finance/payments_salesreporting/faq)). Valve's share stands in the contract the owner signs; the public pages read today do not name it.

## A gentler way in between

- **[Steam Playtest](https://partner.steamgames.com/doc/features/playtest):** free for players and developer, may not be sold, short review. It hangs on a game that already has a place on Steam, so the 100 dollars come first. Good for real graphics cards and for playing together. Rights and the survey matter there too: it is public distribution.
- **[Early Access](https://partner.steamgames.com/doc/store/earlyaccess):** for games in a playable alpha or beta; no promises about the future, not a way to pay for the development. It does not remove any block above.
- **Before paying anything:** hand the zip to friends, as now. That tests the game but does not make unclear recordings legal.

## Already done (from logs, not checked again today)

- [x] Windows, Linux and Mac packages can be built by script and test themselves (Linux twin)
- [x] All 13 chapters, five ways to play and playing together are in the code
- [x] Credits page in the game; no licence in `godot/LICENSES.md` found that forbids a sale
- [x] Drafts: page, survey, shots (this folder)
- [ ] `docs/STORE.md` still describes the old Electron version: its start options, save folder and "no online play" are **wrong for this version**

## Details for the upload

- Cloud saves, if wanted: only `progress.json` (and perhaps `settings.cfg`) in `%APPDATA%\DEEPMAW-game`. Not the whole folder: 407 MB of prepared pictures lie in it.
- `LICENCES.txt` in the package still says "to be confirmed by the owner" and holds a mail address: clean before upload (`docs/RIGHTS.md` no. 9).
- Mac: leave it out at first. The file is not notarized by Apple and was never started on a Mac.

## What an AI session can and cannot do

**Can:** repairs, tests, packages, page texts, pictures of the running game, layouts for capsules from game pictures (then named in the AI answer), upload scripts, answers to reviewers as drafts.
**Cannot or must not:** sign contracts, give identity, bank or tax data, pay, answer "I have the rights", judge sound and feel on a real PC, press Release.

**Not checked:** minimum age for the contract, local consumer and tax law, whether Windows warns about the unsigned program when Steam starts it, exact rules for "full controller support" (only the [Steam Input page](https://partner.steamgames.com/doc/features/steam_controller/getting_started_for_devs) was read).
