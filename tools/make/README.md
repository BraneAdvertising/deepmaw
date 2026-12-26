# The workshop and the judge

`tools/make/workshop.sh [word|all] [seeds=200] [run=1]`: hard checks, then pictures, then three texts for blind judges. `workshop.sh score <folder>`: their score and the table of measures.

**Hard checks** (`godot/test/make/Workshop.cs`, only them: `dotnet run -c Release --project godot/test/make -- workshop all 200`). FAULT has to go, `hint` may be meant. It looks for: does not run; open or inside-out faces; a part more than 6 mm from the part that should hold it (FAULT if it touches nothing at all, hint if it only names the wrong holder and would later break off there); floats, sinks, tips at under 6 degrees; parts running through strangers; joints that jam within their range; height, longest side and weight against `sizes.tsv` (with sources); 50 ms, 12 000 triangles (my own number), 100 KB.
Not found: a thin bar clean through a plate (only points are looked at), parts that jam on another *moving* part, anything about beauty.
Things with known faults run in the ordinary test (`Prove`): each check has to find its own.

**Pictures** (`demo/studio.tscn`): one small picture of each thing in the MAIN test: on a sunny pavement of the real town, at ten times its size away (3 to 12 m, farther if it is large), 640 x 480 points cut out of what a player sees at 1920 x 1080. Swimmers lie in the sea. Animals also in four moments of one stride. About 5 s a still, 25 s a strip, a minute to load the town. Without `--street=1` the same scene makes the old sheet of six sides beside a person, for looking for faults.

**Judges** know nothing of this work and get only `name_N.txt` or `good_N.txt` with their pictures. Two questions, never to the same judge:
1. *What is it?* Mixed in: six things that everybody knows, six broken on purpose.
2. *How well made is it, 1 to 10, as a thing in a game one has paid for, and what is the one worst thing about it?* They are told the word. Mixed in: three models by artists (`known.sh`, CC0, kept outside the repository) and three of ours made coarse and flat. If the first are not clearly above the second, the marks are worth nothing.
Keep `key/` away meanwhile, and look at the end in their records that they opened nothing else. A helper without any tool cannot open a picture here, so they have a file reader. **Daily: one judge for each question and only new or changed words** (`workshop.sh "horse,kiosk"`); three for a milestone.
`answers.tsv` says what counts; lines are written before the word is judged. Later additions carry a date, and then **both** scores are reported.
Bias to know: one kind of judge is not three kinds of people, and marks of different runs may only be compared through the controls.
`results/1`: the old sheets with seven large views. `results/2`: the street; not comparable with 1.

**A lot** (words lane): `lot.py <seed> [100] [40] > lot_N.tsv` draws words and pairs; write `answers_N.tsv` and commit both; `judge.py lot lot_N.tsv <dir> [run]`; `cd godot`, `demo/studio.tscn` with `--street=1 --list=<dir>/key/list.tsv --into=<dir>`; judges for `name_N`, `pair_N` (what is it, what is special about it) and `near_N` (how well made, from three times nearer); `judge.py lotscore answers_N.tsv <dir>`.
**The quality mark counts only from three times nearer** (`results/3`: artists 9.0, flat on purpose 2.1; from the game's distance the two overlap, `results/2`).
Bias of the pairs: everything is shown about equally large, so "tiny" and "giant" can only be told from the paving and the people behind.
**From near, daily:** `judge.py near "horse,tiny red car" <dir> [run]` (library words or phrases, with the eight controls), then the studio, one judge for `near_1.txt`, `judge.py lotscore answers_3.tsv <dir>`.
**Lot of the second kind:** `lot.py <seed> 0 40 kept` (the narrowed set; `visible` was the first try and never run) (only adjectives that can be seen, nouns weighed by how often they are said: needs the Python package wordfreq from outside, its numbers are not kept here), `judge.py lot2 lot_4.tsv <dir>`: `pair`, `size` (beside a grey figure of 1.80 m) and `stuff` (30 balls: what is it made of?).
**Hard checks** cover the whole library now (about 7 minutes for 60 seeds). Part against part is looked at for the first 20 seeds, which hold every age and style. Parts that meet at a common holder are only a hint. `sizes.tsv`: free, fixed, alive, any.

## Words (kin.py)

`python3 tools/make/kin.py <folder of the WordNet 3.1 dict files>` writes `godot/core/Make/Wide/Kin.txt`: nouns without a recipe and the recipe they are nearest to. Only after new recipes or names; the names by hand are in `Wide/Names.txt`. The licence notice at the head of the file stays there.
Adjectives exist now: `Words.Understand("a rusty car").Make(seed)` or `Recipes.Make(name, seed, age, style, wish)`, so pairs of adjective and noun can be put before the judges.

**WARNING, results/3 and the animals of results/4:** they were drawn with the street's surface (game/Make/Shown.cs), not with the one the game uses for typed things and animals (game/Make/MakeView.cs). What they say about materials, glaze, metal, glass and fur is not valid for the game; shapes, names, sizes and the things of the street are. Mended on December 25, 22:50 UTC.
