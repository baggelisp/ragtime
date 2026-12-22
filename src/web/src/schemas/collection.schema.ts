import type { TFunction } from 'i18next'
import { z } from 'zod'
import { MAX_COLLECTION_NAME_LENGTH } from '@/constants/collection.constant'

export const collectionSchema = z.object({
    id: z.string(),
    name: z.string(),
    isSample: z.boolean(),
    documentCount: z.number().int().nonnegative(),
})

export const collectionListSchema = z.array(collectionSchema)

export type Collection = z.infer<typeof collectionSchema>

export const createCollectionFormSchema = (t: TFunction) =>
    z.object({
        name: z
            .string()
            .trim()
            .min(1, t('errors.collectionNameMissing'))
            .max(MAX_COLLECTION_NAME_LENGTH, t('errors.collectionNameInvalid')),
    })

export type CollectionValues = z.infer<
    ReturnType<typeof createCollectionFormSchema>
>
