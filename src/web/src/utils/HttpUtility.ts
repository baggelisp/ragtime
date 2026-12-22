import { z } from 'zod'
import { ERROR_CODES } from '@/constants/errorCode.constant'
import { ApiError } from '@/api/ApiError'
import { SessionUtility } from '@/utils/SessionUtility'

const problemSchema = z.object({ code: z.string() })
const TOO_MANY_REQUESTS = 429

export class HttpUtility {
    /** Resolves only with a successful response, so callers handle one kind of failure. */
    static async request(url: string, init: RequestInit): Promise<Response> {
        const response = await HttpUtility.send(url, init)
        if (response.ok) return response

        const body: unknown = await response.json().catch(() => null)
        const problem = problemSchema.safeParse(body)
        if (problem.success) throw new ApiError(problem.data.code)

        throw new ApiError(
            response.status === TOO_MANY_REQUESTS
                ? ERROR_CODES.rateLimited
                : ERROR_CODES.unknown,
        )
    }

    static decideErrorCode(error: unknown): string {
        return error instanceof ApiError ? error.code : ERROR_CODES.unknown
    }

    private static async send(
        url: string,
        init: RequestInit,
    ): Promise<Response> {
        try {
            return await SessionUtility.send(() => fetch(url, init))
        } catch (error) {
            if (init.signal?.aborted) throw error

            throw new ApiError(ERROR_CODES.network)
        }
    }
}
