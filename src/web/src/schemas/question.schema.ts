import type { TFunction } from 'i18next'
import { z } from 'zod'
import { MAX_QUESTION_LENGTH } from '@/constants/chat.constant'

export const createQuestionSchema = (t: TFunction) =>
    z.object({
        question: z
            .string()
            .trim()
            .min(1, t('errors.questionMissing'))
            .max(MAX_QUESTION_LENGTH, t('errors.questionTooLong')),
    })

export type QuestionValues = z.infer<ReturnType<typeof createQuestionSchema>>
