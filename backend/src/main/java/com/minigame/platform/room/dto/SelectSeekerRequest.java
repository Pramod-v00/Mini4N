package com.minigame.platform.room.dto;

/**
 * Host assigns the seeker explicitly, or omits userId for a random pick among connected players.
 */
public record SelectSeekerRequest(Long userId) {
}
