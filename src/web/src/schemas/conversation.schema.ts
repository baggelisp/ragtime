import { z } from 'zod'
import { citationSchema } from '@/schemas/chat.schema'

export const conversationSummarySchema = z.object({
    id: z.string(),
    title: z.string(),
    updatedAt: z.string(),
})

export const conversationListSchema = z.array(conversationSummarySchema)

export const conversationSchema = z.object({
    id: z.string(),
    title: z.string(),
    exchanges: z.array(
        z.object({
            id: z.string(),
            question: z.string(),
            answer: z.string(),
            citations: z.array(citationSchema),
        }),
    ),
})

export type ConversationSummary = z.infer<typeof conversationSummarySchema>
export type Conversation = z.infer<typeof conversationSchema>
