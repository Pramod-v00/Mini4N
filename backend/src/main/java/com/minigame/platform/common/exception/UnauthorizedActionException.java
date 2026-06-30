package com.minigame.platform.common.exception;

/**
 * Thrown when a user attempts an action they are not permitted to perform.
 */
public class UnauthorizedActionException extends BusinessException {

    public UnauthorizedActionException(String message) {
        super("FORBIDDEN", message);
    }
}
