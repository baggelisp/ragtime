import { z } from 'zod'

export const tokenSchema = z.object({ text: z.string() })

export const citationSchema = z.object({
    index: z.number().int().positive(),
    documentId: z.string(),
    documentName: z.string(),
    chunkId: z.string(),
    preview: z.string(),
})

export const doneSchema = z.object({
    // Null when the answer could not be saved.
    conversationId: z.string().nullable(),
    usage: z.object({
        promptTokens: z.number().nullable(),
        completionTokens: z.number().nullable(),
    }),
})

export const streamErrorSchema = z.object({ code: z.string() })

export type Citation = z.infer<typeof citationSchema>

export type ChatEvent =
    | { type: 'token'; text: string }
    | { type: 'citation'; citation: Citation }
    | { type: 'done'; conversationId: string | null }
    | { type: 'error'; code: string }
