# The owner's first play of the port (file 8, Windows, Ultra), 2026-12-25

Word for word. The number is ours. "The artifact" is the web version; it is the measure for all of this.

> This is my first time downloading and playing. A few notes:

1. deepmaw movement is awkward, especially feet
2. free play customization options are missing
3. too difficult to eat things when you are small, they run away and you have to be too precise
4. eating logic doesn't make sense. For example it seems like I can eat a tree when I'm the same size as it.
5. overall, this still isn't close to as polished as the artifact was. I used to be able to knock down trees when I was that size
6. heat ray is super glitchy and doesn't go far if you shoot at a distance like in the sky, not enough range of motion to hit objects like helicopters from close range
7. animations are bad, like when you latch onto a monster to eat it. Needs lots of improvement to seem like you're actually interacting with the other mesh
8. I'm noticing at larger sizes, buildings are breaking apart when you are not actually touching them yet
9. glitching happening when you grow certain sizes making the whole map look like it's rapidly zooming away from you for 1 second. I noticed it once at a smaller size and again at around 400 ft
10. blood should only be red on the ape monster, deepmaw and the rat are green. The robot can be black like oil.
11. swimming at larger sizes is not balanced. Needs to be faster. Difficult to tell if something is attacking you while your head is above water (like a sea monster)
12. when you are large eating islands that have cities, it's easy to see where the city tile ends underwater
13. okay I'm noticing scaling at larger sizes has that weird 1 second zoom effect problem consistently. It's very annoying.
14. there are weird divots in the ocean when I got past 1 mi. Is that intentional? It looks weird as is. I believe it's related to eating islands.
15. at about 27 mi things are completely glitchy like the clouds and ground shake on walking
16. when you're like 150mi ish, the eating part becomes super boring. There are clearly continents but you can't eat them you just eat weird white caps
17. monsters totally float at around 1500mi I mostly noticed with the rat
18. you have multiple earths in the solar system and the solar system doesn't make sense
19. if you dive in space there's a big glitch
20. the fact that you could eat a monster and then it would come back bigger than you was super frustrating. Eating a monster should not bring it back. Maybe killing it, but not eating it.

> I know you're working on a lot so I'm sure a lot of this is already considered.
> Worked like a charm on my pc on ultra. Graphics still need a lot of improvement but not as much as gameplay.
> I see everything just needs a lot of polish and improvement. Good work so far. Keep going.

---

# Rules of this round (lead)

**Gameplay first, measured on the web version.** The owner liked how the web version plays (js/, branch h33/next). For every point: read how the web does it, MEASURE both (same size, same situation), bring the port to the web's feel or better. No new features, no graphics beyond a point's own fault, until the 20 are closed.

- One owner a point (table). Need a change in another lane's file? Make it small and say so in the log.
- Proof: the fault reproduced BEFORE (number or strip of pictures), the same AFTER, and a check in godot/test that would have caught it. "Reads right in the code" is not proof; write "not verified" then.
- Movement is judged in a strip of at least 12 pictures over 1 to 2 seconds from the side, not in one still.
- Push every finished point alone to your own h33/<lane> branch, port/next merged in first. The rules' sums ("same") are stored anew by the lead.
- What cannot be finished stays out of the push; say what is missing.

| Points | Lane | Told height -> R | What the lead knows |
|---|---|---|---|
| 1 movement, feet | anim | all, first R 0.4 to 10 | 4f2a8343 (longer strides) leaves DEEPMAW in the air 63 % of the time instead of 37: first suspect. Slow heavy steps are wanted, floating is not. Speeds of the web by size count for giants too (steps at R 300: here 1.2 a second, web 0.9) |
| 17 floating | anim | 1500 mi = R 1.05e6 | feet against the ball's surface; worst with SKRITCH |
| 2 Free Play options | ui, with modes | | the web's menu (js/ui.js Menu.cfg, line 359 on): rivals, species, level, size, growth, speed, powers, time until fighting, clock, start world, weather, army. All of them back |
| 20 eaten rivals come back | modes | | Setup.Again = 120 s, at 0.8 to 1.1 of the hero's size (Match.cs, line 125). Who is SWALLOWED never comes back, in any mode against the computer. No rival ever appears bigger than the hero |
| 3 eating while small | city | R 0.1 to 3 | reach and width of the bite, a snap towards what is in front, how early and fast people run; compare catches a minute with the web |
| 4, 5 trees; what fits the mouth | nature | R 0.4 to 10 | nothing as big as the hero is swallowed whole; trees are knocked over from the size the web does it, big ones are bitten apart |
| 6 heat ray | fight | | reach (sky and far ground), pitch up and down, start at the mouth, no jitter, aim at the crosshair, helicopters close by |
| 7 latching on and eating a monster | fight, bodies from anim | | jaws and hands ON the other mesh, both bodies pulled together, bites that move the victim; no gap, no passing through |
| 10 blood | fx | | GORMAUL red; DEEPMAW and SKRITCH green; FERROX black like oil. Sprays, pools, stains, wounds, flesh, sea |
| 8 houses break before they are touched | build | R 20 to 300 | the breaking shape is larger than the visible body |
| 12 edge of the town's tile under water; 14 divots in the sea past 1 mi | sea | R 60 to 3000 | 14: probably the holes of eaten islands |
| 11 swimming | sea, warning on the HUD from ui | R 20 up | faster when large (web's numbers); who attacks from below must be seen and felt with the head above water |
| 9, 13 the map rushes away for a second | pc (core) | 400 ft = R 53, and most larger ones | the eye's arm is 4.8 R + ..., damped by 3 a second (ChaseCamera.Follow): look for jumps in R (meals, Mass), Form at R 1.8, 6, 17, Burst, Fight.Far, laws at 276 m. Growth must be smooth in the PICTURE: eye distance / R constant within 2 % a frame, all the way up |
| 15 clouds and ground shake | ultra | 27 mi = R 19,000 | numbers too large for 32 bits in shaders or transforms, or steps shaking the eye |
| 16 eating continents | late | 150 mi = R 105,000 | the continents one sees must be what one eats, in bites that show; no white caps |
| 18 solar system; 19 diving in space | story | R 1e6 up | one Earth, the planets in order, sizes that make sense; in space C and Space do something sensible or nothing |
| all | play | | acceptance: plays each point as the owner did, before and after |
| web's numbers | qa | | docs/WEB_MEASURES.md: the web's values for points 1, 3, 4, 5, 6, 11 by size, measured in the running web version |

**Added by the owner a few minutes later:** "Movement isn't just a Deepmaw problem. We need far better movement and animations across all monsters." See docs/MOTION.md: point 1 now means all four species, with one lane each.

## Order of work (lead, 04:35 UTC): not everything at once

The owner: tweak what exists over time, do not rebuild unless it is necessary. Movement is the one part where a rebuild is expected, and there a trial comes first.

| Step | Lanes | Starts when |
|---|---|---|
| 1 | pc 9+13, modes 20 and the fields for 2, city 3, nature 4+5, fight 6, fx 10, sea 14+11+12, anim trial with DEEPMAW, qa web numbers | now |
| 2 | ui 2 | modes has named the fields |
| 2 | ultra 15 | pc is out of ChaseCamera.cs (cause found: the eye moves with each step, the point it looks at does not) |
| 2 | build 8 | nature's falling trees are in (same shape of the body) |
| 2 | motion of FERROX, GORMAUL, SKRITCH; anim 17 | the lead has seen the trial |
| 3 | fight 7 | clips of group B |
| 3 | late 16, story 18+19 | step 1 is joined |
| last | play: accepts every point | joined build |

Lean rules for all: only the files needed, no subagents, numbers before pictures, only the checks a change touches, the full set once at the end, a short message to the lead, then stop.
