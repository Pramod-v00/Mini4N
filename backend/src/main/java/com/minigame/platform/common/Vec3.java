package com.minigame.platform.common;

/**
 * 3D vector for server-side distance checks during gameplay.
 */
public record Vec3(double x, double y, double z) {

    public double distanceTo(Vec3 other) {
        double dx = x - other.x;
        double dy = y - other.y;
        double dz = z - other.z;
        return Math.sqrt(dx * dx + dy * dy + dz * dz);
    }
}
