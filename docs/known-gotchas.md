# Known Gotchas

- Vision occlusion and projectile stopping both depend on the `Obstacle` layer: the sensor linecasts against its obstacle mask, and projectiles destroy themselves on colliders in that mask. A visible wall or crate on another layer will not fulfill those checks.
- Project setup ignores collisions for Projectile–Guard and Projectile–Projectile layer pairs. This is separate from the projectile trigger code that checks player hits and obstacle impacts.
- Generated level directional lights and character renderers have shadow casting disabled. Project setup also disables main-light and other URP shadows and enables the SRP Batcher; do not assume real-time shadows are available on the target mobile setup.
- Vision checks are staggered by guard index and configured interval, not run on every physics tick. The default interval is five `FixedUpdate` ticks; each sensor's checks can occur on different ticks.
- Hiding is represented by a player overlap count, so overlapping hiding triggers keep the player hidden until the last exit. Each individual `HidingSpot` tracks only one occupant.
- The numbered validation menu method checks tags and layers only. Its success log mentions build scenes, but there is no scene-list validation in that method.