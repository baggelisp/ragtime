import {
    ERROR_MESSAGE_KEYS,
    FAILURE_MESSAGE_KEYS,
} from '@/constants/errorCode.constant'

export class ErrorUtility {
    static decideMessageKey(code: string | null): string {
        return ERROR_MESSAGE_KEYS.get(code ?? '') ?? 'errors.unknown'
    }

    static decideFailureKey(code: string | null): string {
        return (
            FAILURE_MESSAGE_KEYS.get(code ?? '') ?? 'failures.ingestionFailed'
        )
    }
}
