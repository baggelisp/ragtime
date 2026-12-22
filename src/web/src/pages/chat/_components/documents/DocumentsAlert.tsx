type DocumentsAlertProps = { message: string | null }

const DocumentsAlert = ({ message }: DocumentsAlertProps) => {
    if (!message) return null

    return (
        <p
            role="alert"
            className="rounded-lg border border-danger/50 bg-surface p-3 text-sm text-danger"
        >
            {message}
        </p>
    )
}

export default DocumentsAlert
