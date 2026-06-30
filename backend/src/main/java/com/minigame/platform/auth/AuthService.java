package com.minigame.platform.auth;

import com.minigame.platform.auth.dto.LoginRequest;
import com.minigame.platform.auth.dto.RegisterRequest;
import com.minigame.platform.auth.dto.TokenResponse;
import com.minigame.platform.common.exception.BusinessException;
import com.minigame.platform.common.exception.RateLimitExceededException;
import com.minigame.platform.config.JwtProperties;
import com.minigame.platform.security.JwtService;
import com.minigame.platform.security.RateLimitService;
import com.minigame.platform.user.UserEntity;
import com.minigame.platform.user.UserRepository;
import org.springframework.security.crypto.password.PasswordEncoder;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.security.NoSuchAlgorithmException;
import java.time.Duration;
import java.time.Instant;
import java.util.HexFormat;

/**
 * Handles registration, login, token refresh, and refresh-token revocation.
 */
@Service
public class AuthService {

    private final UserRepository userRepository;
    private final RefreshTokenRepository refreshTokenRepository;
    private final PasswordEncoder passwordEncoder;
    private final JwtService jwtService;
    private final JwtProperties jwtProperties;
    private final RateLimitService rateLimitService;

    public AuthService(UserRepository userRepository,
                       RefreshTokenRepository refreshTokenRepository,
                       PasswordEncoder passwordEncoder,
                       JwtService jwtService,
                       JwtProperties jwtProperties,
                       RateLimitService rateLimitService) {
        this.userRepository = userRepository;
        this.refreshTokenRepository = refreshTokenRepository;
        this.passwordEncoder = passwordEncoder;
        this.jwtService = jwtService;
        this.jwtProperties = jwtProperties;
        this.rateLimitService = rateLimitService;
    }

    @Transactional
    public TokenResponse register(RegisterRequest request, String clientKey) {
        enforceRate("register:" + clientKey, 5, Duration.ofHours(1));
        if (userRepository.existsByUsername(request.username())) {
            throw new BusinessException("USERNAME_TAKEN", "Username already exists");
        }
        if (userRepository.existsByEmail(request.email())) {
            throw new BusinessException("EMAIL_TAKEN", "Email already registered");
        }
        UserEntity user = new UserEntity();
        user.setUsername(request.username());
        user.setEmail(request.email());
        user.setDisplayName(request.displayName());
        user.setPasswordHash(passwordEncoder.encode(request.password()));
        userRepository.save(user);
        return issueTokens(user);
    }

    @Transactional
    public TokenResponse login(LoginRequest request, String clientKey) {
        enforceRate("login:" + clientKey, 20, Duration.ofHours(1));
        UserEntity user = userRepository.findByUsername(request.username())
                .orElseThrow(() -> new BusinessException("INVALID_CREDENTIALS", "Invalid username or password"));
        if (!passwordEncoder.matches(request.password(), user.getPasswordHash())) {
            throw new BusinessException("INVALID_CREDENTIALS", "Invalid username or password");
        }
        return issueTokens(user);
    }

    @Transactional
    public TokenResponse refresh(String refreshToken) {
        String hash = hashToken(refreshToken);
        RefreshTokenEntity stored = refreshTokenRepository.findByTokenHashAndRevokedFalse(hash)
                .orElseThrow(() -> new BusinessException("INVALID_REFRESH", "Refresh token invalid or revoked"));
        enforceRate("refresh:" + stored.getUser().getId(), 60, Duration.ofHours(1));
        if (stored.isExpired()) {
            stored.setRevoked(true);
            throw new BusinessException("EXPIRED_REFRESH", "Refresh token expired");
        }
        stored.setRevoked(true);
        return issueTokens(stored.getUser());
    }

    private TokenResponse issueTokens(UserEntity user) {
        String access = jwtService.generateAccessToken(user.getId(), user.getUsername());
        String refreshValue = jwtService.generateRefreshTokenValue();
        RefreshTokenEntity refresh = new RefreshTokenEntity();
        refresh.setUser(user);
        refresh.setTokenHash(hashToken(refreshValue));
        refresh.setExpiresAt(jwtService.refreshTokenExpiry());
        refreshTokenRepository.save(refresh);
        return new TokenResponse(
                access,
                refreshValue,
                jwtProperties.accessTokenMinutes() * 60L,
                jwtProperties.refreshTokenDays() * 86400L
        );
    }

    private void enforceRate(String key, int capacity, Duration window) {
        if (!rateLimitService.tryConsume(key, capacity, window)) {
            throw new RateLimitExceededException("Rate limit exceeded for " + key.split(":")[0]);
        }
    }

    static String hashToken(String token) {
        try {
            MessageDigest digest = MessageDigest.getInstance("SHA-256");
            byte[] hash = digest.digest(token.getBytes(StandardCharsets.UTF_8));
            return HexFormat.of().formatHex(hash);
        } catch (NoSuchAlgorithmException e) {
            throw new IllegalStateException(e);
        }
    }
}
