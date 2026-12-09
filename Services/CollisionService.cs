using Microsoft.Xna.Framework;
using OrbitDefender.Models;

namespace OrbitDefender.Services;

public sealed class CollisionService : ICollisionService
{
    public bool PlayerHitsAsteroid(PlayerShip player, Asteroid asteroid)
    {
        return AreIntersecting(player.Position, player.Radius, asteroid.Position, asteroid.Radius);
    }

    public bool ShotHitsAsteroid(LaserShot shot, Asteroid asteroid)
    {
        var beam = shot.Bounds;
        var closestPoint = new Vector2(
            MathHelper.Clamp(asteroid.Position.X, beam.Left, beam.Right),
            MathHelper.Clamp(asteroid.Position.Y, beam.Top, beam.Bottom));
        return Vector2.DistanceSquared(asteroid.Position, closestPoint) <= asteroid.Radius * asteroid.Radius;
    }

    private static bool AreIntersecting(Vector2 aPosition, float aRadius, Vector2 bPosition, float bRadius)
    {
        var maxDistance = aRadius + bRadius;
        return Vector2.DistanceSquared(aPosition, bPosition) <= maxDistance * maxDistance;
    }
}
