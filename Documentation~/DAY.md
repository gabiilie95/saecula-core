# The day (Saecula.Core.Day)

Moved from Ancient Empires on 2026-12-12 (`ClockRules`, `HoursLight`, `LightBalance`: GUIDs and the `Ancient.Rts` namespace kept).

| Type | What |
|---|---|
| `ClockRules` | A day's length by pace, the sun's height from the clock (0 midnight, 0.25 dawn, 0.5 noon, 0.75 dusk), the uneven pace (the dark hours go by faster: a night is about a fifth of the day), `Advance`. |
| `HoursLight` | The night factor the light uses (a wide dusk and dawn), the moon's boost and fills. Switch `ANCIENT_HOURS_LIGHT`. |
| `LightBalance` | The high sun and the day's ambient a little lower, so pale stone does not clip. |
| `DayLight` | The sun's elevation and yaw, the sun and moon colour and intensity, the ambient sky, equator and ground, as `ClimateDirector.Light` computed them. |
| `DayClock` | One game's clock on these rules: `Tick(dt)`, `Hour`, `SunHeight`, `Night`, `IsDay`, `PinHour`, `Text`. |
| `DayRig.Apply(light, clock, cloud, nightLift)` | Sets a directional light and the trilight ambient from a clock. |

Ancient Empires keeps its weather, seasons, haze, sky and look pass in `ClimateDirector` and calls `DayLight` for the sun and the ambient sky and ground. Subura has `SuburaDay` (a `DayClock` and `DayRig`).
