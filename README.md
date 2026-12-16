# DEEPMAW

A browser kaiju game: start at 1.4 m, eat your way through a city, the seas, the continents, the solar system and the cosmos, then become a star.

## Play locally

```bash
python3 -m http.server 8000
```
Then open http://localhost:8000/ (add `?beta=1` for every story chapter and the new kaiju models).

No build step and no dependencies: three.js is vendored in `lib/`.

## Working on it with an AI

Read [AGENTS.md](AGENTS.md) first (Claude Code loads it automatically through CLAUDE.md). The short version:

- Work on the `friend` branch, commit and push after each change.
- Every session appends what it did, what it tested and what is unverified to [docs/AI_LOG.md](docs/AI_LOG.md).
- Run `bash tools/test/run_all.sh` before pushing changes to `js/`.

## Bug reports

In the game's browser console run `__dmDiag()` and paste the JSON it returns. It records caught errors, stalls and the game state around them.
