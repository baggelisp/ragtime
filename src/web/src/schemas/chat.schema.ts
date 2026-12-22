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

/** The name is open: a tool added later must not break the stream. */
export const toolSchema = z.object({
    id: z.string(),
    name: z.string(),
    status: z.enum(['started', 'finished', 'failed']),
    detail: z.string().nullable(),
})

export type ToolStep = z.infer<typeof toolSchema>

export type Citation = z.infer<typeof citationSchema>

export type ChatEvent =
    | { type: 'token'; text: string }
    | { type: 'citation'; citation: Citation }
    | { type: 'tool'; step: ToolStep }
    | { type: 'done'; conversationId: string | null }
    | { type: 'error'; code: string }
