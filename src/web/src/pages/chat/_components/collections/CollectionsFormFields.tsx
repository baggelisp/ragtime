import { useTranslation } from 'react-i18next'
import type { CollectionValues } from '@/schemas/collection.schema'
import { ErrorUtility } from '@/utils/ErrorUtility'
import { HttpUtility } from '@/utils/HttpUtility'
import { useCollectionForm } from '../../_hooks/useCollectionForm'
import { useCreateCollection } from '../../_hooks/useCreateCollection'

type CollectionsFormFieldsProps = { onDone: () => void }

const FIELD_ID = 'collection-name'
const ERROR_ID = 'collection-name-error'

const CollectionsFormFields = ({ onDone }: CollectionsFormFieldsProps) => {
    const { t } = useTranslation()
    const { form, field } = useCollectionForm(t)
    const creation = useCreateCollection()
    const errorMessage = form.formState.errors.name?.message ?? null
    const isInvalid = errorMessage !== null

    const handleFailure = (error: Error) => {
        const code = HttpUtility.decideErrorCode(error)
        form.setError('name', {
            message: t(ErrorUtility.decideMessageKey(code)),
        })
    }
    const createCollection = ({ name }: CollectionValues) => {
        creation.mutate(name, { onSuccess: onDone, onError: handleFailure })
    }

    return (
        <form
            noValidate
            onSubmit={form.handleSubmit(createCollection)}
            className="flex w-full flex-col gap-2"
        >
            <label htmlFor={FIELD_ID} className="text-sm font-medium">
                {t('collections.name')}
            </label>
            <input
                id={FIELD_ID}
                autoFocus
                autoComplete="off"
                aria-invalid={isInvalid}
                aria-describedby={ERROR_ID}
                className="min-h-10 rounded-lg border border-field bg-surface px-3 text-base"
                name={field.name}
                value={field.value}
                onChange={field.onChange}
                onBlur={field.onBlur}
            />
            <p id={ERROR_ID} role="alert" className="text-sm text-danger">
                {errorMessage}
            </p>
            <div className="flex flex-wrap gap-2">
                <button
                    type="submit"
                    disabled={creation.isPending}
                    className="min-h-10 rounded-full bg-accent px-4 text-sm font-semibold text-on-accent disabled:opacity-60"
                >
                    {t('collections.create')}
                </button>
                <button
                    type="button"
                    onClick={onDone}
                    className="min-h-10 rounded-full border border-field px-4 text-sm font-semibold"
                >
                    {t('common.cancel')}
                </button>
            </div>
        </form>
    )
}

export default CollectionsFormFields
