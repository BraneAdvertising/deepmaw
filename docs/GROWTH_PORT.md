# Seconds per doubling, port beside web
Free Play, Normal, 12 seeds, both test players (`dotnet run --project godot/test/modes -- pace 12 0.6` and `pace 12 human`). Middle / longest of the runs in which no rival was swallowed; in brackets the number of runs with one, and their middle. Web: docs/WEB_MEASURES.md, "Growing", spread evenly over the doublings (its computer player, without rivals and army). Before: ecfe478b, measured with the newer newcomer (it bites houses once the sign has named them). After: with port/next f73b6149, whose "small ones eat all round" also made R 1 to 16 faster.

| R | web | good, before | good, after | newcomer, before | newcomer, after |
|---|---|---|---|---|---|
| 1 to 2 | 49 | 34 / 49 | 34 / 49 | 35 / 45 | 34 / 88 |
| 2 to 4 | 57 | 33 / 67 | 33 / 37 | 31 / 33 | 33 / 105 |
| 4 to 8 | 54 | 34 / 101 (1: 84) | 34 / 45 (1: 119) | 68 / 146 | 33 / 105 (1: 78) |
| 8 to 16 | 68 | 58 / 62 (6: 60) | 83 / 83 (10: 63) | 55 / 80 (8: 80) | 84 / 84 (10: 93) |
| 16 to 32 | 64 | 35 / 71 (3: 51) | 35 / 35 (7: 38) | 35 / 163 (7: 39) | 35 / 35 (8: 57) |
| 32 to 64 | 76 | 63 / 129 (1: 35) | 35 / 42 | 38 / 183 (1: 46) | 35 / 55 |
| 64 to 128 | 95 | 120 / 214 | 61 / 61 | 61 / 90 | 57 / 74 |
| 128 to 256 | 75 | 46 / 46 (2: 46) | 46 / 46 | 46 / 46 (1: 108) | 46 / 46 |
| 256 to 512 | 69 | 15 / 15 | 15 / 17 | 15 / 28 | 15 / 30 |
| 512 to 1024 | 67 | 23 / 35 (4: 31) | 23 / 35 (2: 23) | 26 / 104 | 35 / 81 |
| 1024 to 2048 | 52 | 30 / 35 | 30 / 44 (1: 30) | 31 / 44 | 31 / 41 |
| 2048 to 4096 | 52 | 42 / 55 (1: 42) | 42 / 55 (1: 42) | 47 / 96 | 46 / 54 |
| 4096 to 8192 | 52 | 25 / 46 (2: 40) | 21 / 27 | 33 / 40 | 22 / 36 |
| 8192 to 1.638E+04 | 47 | 27 / 59 | 18 / 21 | 47 / 84 | 17 / 33 |
| 1.638E+04 to 3.277E+04 | 45 | 24 / 29 | 21 / 30 | 26 / 50 | 31 / 49 |
| 3.277E+04 to 6.554E+04 | 45 | 36 / 40 | 36 / 36 | 40 / 67 | 36 / 45 |
| 6.554E+04 to 1.311E+05 | 46 | 27 / 29 | 27 / 32 | 27 / 41 | 34 / 45 |
| 1.311E+05 to 2.621E+05 | 48 | 13 / 19 | 13 / 13 | 13 / 13 | 13 / 29 |
| 2.621E+05 to 5.243E+05 | 48 | 19 / 35 | 18 / 28 | 18 / 33 | 22 / 38 |
| 5.243E+05 to 1.049E+06 | 48 | 52 / 92 | 61 / 78 | 49 / 142 | 36 / 95 |
| 1.049E+06 to 1.2E+06 | 9 | 20 / 51 | 21 / 46 | 8 / 41 | 8 / 25 |
