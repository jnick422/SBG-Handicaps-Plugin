# Handicaps

Add modifiers for players' starting score and swing speed/power per player. 

To download and/or install the mod, please check out the [Github releases](https://github.com/jnick422/SBG-Handicaps-Plugin/releases) page. Each handicap is modular and the individual dll's can be dropped into the appropriate plugins folder. This was made and tested with BepInEx, other mod installers are not tested.

**Note**: This assumes you have the [BepInEx plugin/modding framework](https://github.com/bepinex/bepinex) installed. If you do not, you will need to [install and configure it](https://docs.bepinex.dev/articles/user_guide/installation/index.html).

## Swing Handicap

Change the players swing speed from anywhere to 10-300% power. At 100% power, the plugin attempts to be a no opt.
**Note**: To achieve past 200% and not break the rocket club and jumbo burger swings, the drag wind coefficient had to be changed. The gauge tries its best to match where the ball will land, but the base gauge does not take wind into account. The further the shot and higher the power percent increase, the more inaccurate it gets.

## Score Handicap

Change a players starting score to be anywhere from -500 to 500. 
