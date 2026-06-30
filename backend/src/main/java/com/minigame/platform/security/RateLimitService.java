package com.minigame.platform.security;

import io.github.bucket4j.Bandwidth;
import io.github.bucket4j.Bucket;
import io.github.bucket4j.Refill;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.stereotype.Service;

import java.time.Duration;
import java.util.Map;
import java.util.concurrent.ConcurrentHashMap;

/**
 * In-memory token-bucket rate limiter keyed by action + subject.
 */
@Service
public class RateLimitService {

    private final Map<String, Bucket> buckets = new ConcurrentHashMap<>();
    private final boolean disabled;

    public RateLimitService(@Value("${minigame.test.disable-rate-limits:false}") boolean disabled) {
        this.disabled = disabled;
    }

    public boolean tryConsume(String key, int capacity, Duration window) {
        if (disabled) {
            return true;
        }
        Bucket bucket = buckets.computeIfAbsent(key, k -> newBucket(capacity, window));
        return bucket.tryConsume(1);
    }

    private static Bucket newBucket(int capacity, Duration window) {
        Bandwidth limit = Bandwidth.classic(capacity, Refill.greedy(capacity, window));
        return Bucket.builder().addLimit(limit).build();
    }
}
