using Ancient.Rts;
using UnityEngine;

namespace Saecula.Core.Day
{
    // The day's light on a scene: a directional light for the sun (by day) and the moon (by night) and the three ambient colours, from the clock, on the shared sums (DayLight). For a game with no weather of its own
    // (Subura): cloud and nightLift are plain numbers it may set. Ancient Empires' ClimateDirector does the same with its weather, seasons, haze, sky and look pass on top, through DayLight.
    public static class DayRig
    {
        public static void Apply(Light sun, DayClock clock, float cloud = 0f, float nightLift = 0f)
        {
            float height = clock.SunHeight;
            float night = clock.Night, day = 1f - night;
            if (sun != null)
            {
                sun.transform.rotation = DayLight.Rotation(height, clock.TimeOfDay, day);
                sun.color = DayLight.LightColour(DayLight.SunColour(height, Color.white), day);
                sun.intensity = DayLight.Intensity(height, day, cloud, nightLift);
            }
            float amb = LightBalance.Ambient(height);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = DayLight.AmbientSky(day, cloud, amb, nightLift);
            RenderSettings.ambientEquatorColor = DayLight.AmbientEquator(day, cloud, amb, nightLift);
            RenderSettings.ambientGroundColor = DayLight.AmbientGround(day, amb, Color.white);
            if (HoursLight.On)
            {
                RenderSettings.ambientSkyColor += HoursLight.SkyFill(night);
                RenderSettings.ambientEquatorColor += HoursLight.EquatorFill(night);
                RenderSettings.ambientGroundColor += HoursLight.GroundFill(night);
            }
        }
    }
}
