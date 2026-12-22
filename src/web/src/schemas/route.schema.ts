import { z } from 'zod'

/** What this app keeps in a history entry. Anything else reads as empty. */
export const routeStateSchema = z
    .object({
        viewKey: z.string().optional(),
        isAsking: z.boolean().optional(),
    })
    .catch({})
