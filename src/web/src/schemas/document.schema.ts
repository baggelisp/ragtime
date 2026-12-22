import { z } from 'zod'

export const documentSchema = z.object({
    id: z.string(),
    collectionId: z.string(),
    name: z.string(),
    status: z.enum(['processing', 'ready', 'failed']),
    failureCode: z.string().nullable(),
    createdAt: z.string(),
    isSample: z.boolean(),
})

export const documentListSchema = z.array(documentSchema)

export const passageSchema = z.object({
    id: z.string(),
    documentId: z.string(),
    documentName: z.string(),
    index: z.number(),
    text: z.string(),
})

export type DocumentResponse = z.infer<typeof documentSchema>
export type Passage = z.infer<typeof passageSchema>
