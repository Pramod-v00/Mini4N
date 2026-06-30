package com.minigame.platform.chat;

import com.minigame.platform.common.exception.BusinessException;
import com.minigame.platform.common.exception.RateLimitExceededException;
import com.minigame.platform.room.RoomEntity;
import com.minigame.platform.room.RoomService;
import com.minigame.platform.security.RateLimitService;
import com.minigame.platform.user.UserEntity;
import com.minigame.platform.user.UserService;
import com.minigame.platform.websocket.RoomEventPublisher;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.time.Duration;

/**
 * Lobby chat with persistence and rate limiting.
 */
@Service
public class ChatService {

    private final ChatMessageRepository chatMessageRepository;
    private final RoomService roomService;
    private final UserService userService;
    private final RateLimitService rateLimitService;
    private final RoomEventPublisher eventPublisher;

    public ChatService(ChatMessageRepository chatMessageRepository,
                       RoomService roomService,
                       UserService userService,
                       RateLimitService rateLimitService,
                       RoomEventPublisher eventPublisher) {
        this.chatMessageRepository = chatMessageRepository;
        this.roomService = roomService;
        this.userService = userService;
        this.rateLimitService = rateLimitService;
        this.eventPublisher = eventPublisher;
    }

    @Transactional
    public ChatMessageDto sendMessage(Long userId, Long roomId, String text) {
        if (text == null || text.isBlank()) {
            throw new BusinessException("EMPTY_MESSAGE", "Message cannot be empty");
        }
        if (text.length() > 500) {
            throw new BusinessException("MESSAGE_TOO_LONG", "Message exceeds 500 characters");
        }
        if (!rateLimitService.tryConsume("chat:" + userId, 10, Duration.ofSeconds(10))) {
            throw new RateLimitExceededException("Chat rate limit exceeded");
        }
        RoomEntity room = roomService.loadRoom(roomId);
        ensureMember(room, userId);
        UserEntity user = userService.requireUser(userId);
        ChatMessageEntity entity = new ChatMessageEntity(room, user, text.trim());
        chatMessageRepository.save(entity);
        ChatMessageDto dto = new ChatMessageDto(
                entity.getId(),
                roomId,
                userId,
                user.getDisplayName(),
                entity.getMessage(),
                entity.getSentAt()
        );
        eventPublisher.publishChatMessage(roomId, dto);
        return dto;
    }

    private void ensureMember(RoomEntity room, Long userId) {
        boolean member = room.getPlayers().stream()
                .anyMatch(p -> p.getUser().getId().equals(userId));
        if (!member) {
            throw new BusinessException("NOT_IN_ROOM", "User is not in this room");
        }
    }

    public record ChatMessageDto(
            Long id,
            Long roomId,
            Long userId,
            String displayName,
            String message,
            java.time.Instant sentAt
    ) {
    }
}
