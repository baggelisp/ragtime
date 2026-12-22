import {
    ERROR_MESSAGE_KEYS,
    FAILURE_MESSAGE_KEYS,
    type ErrorMessageKey,
    type FailureMessageKey,
} from '@/constants/errorCode.constant'

export class ErrorUtility {
    static decideMessageKey(code: string | null): ErrorMessageKey {
        return ERROR_MESSAGE_KEYS.get(code ?? '') ?? 'errors.unknown'
    }

    static decideFailureKey(code: string | null): FailureMessageKey {
        return (
            FAILURE_MESSAGE_KEYS.get(code ?? '') ?? 'failures.ingestionFailed'
        )
    }
}
