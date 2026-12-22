import { zodResolver } from '@hookform/resolvers/zod'
import type { TFunction } from 'i18next'
import { useController, useForm } from 'react-hook-form'
import {
    createCollectionFormSchema,
    type CollectionValues,
} from '@/schemas/collection.schema'

export const useCollectionForm = (t: TFunction) => {
    const form = useForm<CollectionValues>({
        resolver: zodResolver(createCollectionFormSchema(t)),
        defaultValues: { name: '' },
    })
    const { field } = useController({ control: form.control, name: 'name' })

    return { form, field }
}
