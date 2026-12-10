# Chroma Core: Postmortem

*Draft. Change anything in [brackets] and rewrite it in your own words before presenting.*

## What is the game?
Chroma Core is a top-down arcade game. You are a cube that can be red, blue or green, and you press SPACE to switch. Shards fly in from the edges. Matching colors get absorbed for points, and wrong colors cost a life. Every 10 points the shards come faster.

## What went right
- **I kept the idea small.** The whole game is one arena, one player and one enemy type, so I could finish the core mechanic first and spend the rest of the time making it look and feel good.
- **The feedback on my pitch helped.** My first pitch had the player grow bigger with every absorb, plus a pickup to shrink back down. My instructor pointed out that this made two difficulty curves, and one of them forced you to lose eventually. Cutting it made the game simpler and more fair.
- **Game feel.** Bloom, particle bursts, trails, screen shake, a color split on hits and slow motion on game over make every action feel satisfying.
- **No outside assets.** The shapes, textures, music and sound effects are all made in code, so there's nothing to license or credit.

## What went wrong
- **Post-processing worked in the editor but not in the build.** I set up the bloom and effects in code at runtime, and Unity stripped those shaders out of the build because no scene used them. I fixed it by saving the effects as a Volume Profile asset and putting a global Volume in each scene.
- **The colors washed out.** With ACES tonemapping on, the bright glow colors turned pale and almost white, which is bad in a game about telling colors apart. I removed tonemapping and used more saturated base colors.
- **The pacing was slow at first.** Early rounds took too long to get interesting, so I made shards spawn sooner and move faster at the start.
- [Add anything else that was hard for you.]

## What I would do differently next time
- **Make a build early and often.** Some problems only show up in the build, not in the editor.
- **Playtest with other people sooner** to tune difficulty, instead of guessing.
- [Add your own: plan time better, add a tutorial, more enemy types, leaderboards, etc.]
