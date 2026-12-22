export const ERROR_CODES = {
    network: 'network',
    unknown: 'unknown',
    streamInterrupted: 'stream_interrupted',
    rateLimited: 'rate_limited',
    fileEmpty: 'file_empty',
    fileTypeNotSupported: 'file_type_not_supported',
    fileTooLarge: 'file_too_large',
    tooManyFiles: 'too_many_files',
} as const

export const ERROR_MESSAGE_KEYS = new Map([
    ['network', 'errors.network'],
    ['stream_interrupted', 'errors.streamInterrupted'],
    ['rate_limited', 'errors.rateLimited'],
    ['question_missing', 'errors.questionMissing'],
    ['question_too_long', 'errors.questionTooLong'],
    ['no_documents', 'errors.noDocuments'],
    ['model_preparing', 'errors.modelPreparing'],
    ['generation_failed', 'errors.generationFailed'],
    ['file_missing', 'errors.fileMissing'],
    ['file_empty', 'errors.fileEmpty'],
    ['file_type_not_supported', 'errors.fileTypeNotSupported'],
    ['file_too_large', 'errors.fileTooLarge'],
    ['too_many_files', 'errors.tooManyFiles'],
    ['sample_read_only', 'errors.sampleReadOnly'],
    ['document_not_found', 'errors.documentNotFound'],
    ['passage_not_found', 'errors.passageNotFound'],
])

export const FAILURE_MESSAGE_KEYS = new Map([
    ['no_text_found', 'failures.noTextFound'],
    ['file_unreadable', 'failures.fileUnreadable'],
    ['document_too_long', 'failures.documentTooLong'],
    ['ingestion_failed', 'failures.ingestionFailed'],
])
