import { zodResolver } from '@hookform/resolvers/zod'
import type { TFunction } from 'i18next'
import { useController, useForm } from 'react-hook-form'
import {
    createQuestionSchema,
    type QuestionValues,
} from '@/schemas/question.schema'

export const useQuestionForm = (t: TFunction) => {
    const form = useForm<QuestionValues>({
        resolver: zodResolver(createQuestionSchema(t)),
        defaultValues: { question: '' },
    })
    const { field } = useController({ control: form.control, name: 'question' })

    return { form, field }
}
