# The workshop and the judge

`tools/make/workshop.sh [word|all] [seeds=200] [run=1]`: hard checks, then pictures, then three texts for blind judges. `workshop.sh score <folder>`: their score and the table of measures.

**Hard checks** (`godot/test/make/Workshop.cs`, only them: `dotnet run -c Release --project godot/test/make -- workshop all 200`). FAULT has to go, `hint` may be meant. It looks for: does not run; open or inside-out faces; a part more than 6 mm from the part that should hold it (FAULT if it touches nothing at all, hint if it only names the wrong holder and would later break off there); floats, sinks, tips at under 6 degrees; parts running through strangers; joints that jam within their range; height, longest side and weight against `sizes.tsv` (with sources); 50 ms, 12 000 triangles (my own number), 100 KB.
Not found: a thin bar clean through a plate (only points are looked at), parts that jam on another *moving* part, anything about beauty.
Things with known faults run in the ordinary test (`Prove`): each check has to find its own.

**Pictures** (`demo/make.tscn`, 3 s a thing on this machine): six sides and one beside a grey figure of 1.80 m, in the game's light, under random names. What is written on things is drawn nowhere yet, so it is not in the pictures: signs suffer from that.

**Judges**: three helpers that did not see this work, each with its own order. They get `say_N.txt` and the picture files, nothing else; keep `key/` away from the folder meanwhile, and look at the end in their records that they opened nothing else. Mixed in: six things that everybody knows and six broken on purpose. A helper without any tool cannot open a picture here, so they have a file reader.
`answers.tsv` says what counts; it was written before the first picture was judged. Additions carry a date in the last column, and then **both** scores are reported.
Bias to know: 33 street things in one row help each other ("another thing from the street"); one kind of judge is not three kinds of people.

**Pairs adjective + noun**: not built, because there are no adjectives yet. They need a way to ask for one (`Recipes.Make` has only age and style).

## Words (kin.py)

`python3 tools/make/kin.py <folder of the WordNet 3.1 dict files>` writes `godot/core/Make/Wide/Kin.txt`: nouns without a recipe and the recipe they are nearest to. Only after new recipes or names; the names by hand are in `Wide/Names.txt`. The licence notice at the head of the file stays there.
Adjectives exist now: `Words.Understand("a rusty car").Make(seed)` or `Recipes.Make(name, seed, age, style, wish)`, so pairs of adjective and noun can be put before the judges.
