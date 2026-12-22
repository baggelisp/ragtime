const PATIENCE_MILLISECONDS = 10_000
const FIRST_SERVER_ERROR = 500

/**
 * A visitor without a cookie gets a new session with every request, and the last one wins.
 * So one request goes alone, and the rest follow once it has brought the cookie.
 */
export class SessionUtility {
    private static isOpen = false
    private static turn: Promise<void> | null = null

    static async send(request: () => Promise<Response>): Promise<Response> {
        while (SessionUtility.turn) await SessionUtility.turn
        if (SessionUtility.isOpen) return request()

        const response = request()
        SessionUtility.turn = SessionUtility.takeTurn(response)

        return response
    }

    static reset(): void {
        SessionUtility.isOpen = false
        SessionUtility.turn = null
    }

    /** Ends when the request is over. After a failure the next one tries alone. */
    private static async takeTurn(response: Promise<Response>): Promise<void> {
        const answered = response.then(
            ({ status }) => status < FIRST_SERVER_ERROR,
            () => false,
        )
        // A request that never ends must not hold the page.
        const overdue = new Promise<boolean>((resolve) =>
            setTimeout(() => resolve(true), PATIENCE_MILLISECONDS),
        )
        SessionUtility.isOpen = await Promise.race([answered, overdue])
        SessionUtility.turn = null
    }
}
