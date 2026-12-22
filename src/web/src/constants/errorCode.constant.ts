export const ERROR_CODES = {
    network: 'network',
    unknown: 'unknown',
    streamInterrupted: 'stream_interrupted',
    rateLimited: 'rate_limited',
    passageNotFound: 'passage_not_found',
    conversationNotFound: 'conversation_not_found',
    conversationFull: 'conversation_full',
    fileEmpty: 'file_empty',
    fileTypeNotSupported: 'file_type_not_supported',
    fileTooLarge: 'file_too_large',
    tooManyFiles: 'too_many_files',
    agentNotSupported: 'agent_not_supported',
    agentRateLimited: 'agent_rate_limited',
} as const

const ERROR_KEYS_BY_CODE = {
    network: 'errors.network',
    stream_interrupted: 'errors.streamInterrupted',
    rate_limited: 'errors.rateLimited',
    question_missing: 'errors.questionMissing',
    question_too_long: 'errors.questionTooLong',
    no_documents: 'errors.noDocuments',
    model_preparing: 'errors.modelPreparing',
    generation_failed: 'errors.generationFailed',
    file_missing: 'errors.fileMissing',
    file_empty: 'errors.fileEmpty',
    file_type_not_supported: 'errors.fileTypeNotSupported',
    file_too_large: 'errors.fileTooLarge',
    too_many_files: 'errors.tooManyFiles',
    sample_read_only: 'errors.sampleReadOnly',
    document_not_found: 'errors.documentNotFound',
    passage_not_found: 'errors.passageNotFound',
    model_unavailable: 'errors.modelUnavailable',
    cross_site_request: 'errors.crossSiteRequest',
    conversation_not_found: 'errors.conversationNotFound',
    conversation_full: 'errors.conversationFull',
    too_many_collections: 'errors.tooManyCollections',
    collection_name_taken: 'errors.collectionNameTaken',
    collection_name_invalid: 'errors.collectionNameInvalid',
    collection_not_found: 'errors.collectionNotFound',
    agent_not_supported: 'errors.agentNotSupported',
    agent_limit_reached: 'errors.agentLimitReached',
    agent_rate_limited: 'errors.agentRateLimited',
} as const

const FAILURE_KEYS_BY_CODE = {
    no_text_found: 'failures.noTextFound',
    file_unreadable: 'failures.fileUnreadable',
    document_too_long: 'failures.documentTooLong',
    ingestion_failed: 'failures.ingestionFailed',
} as const

export type ErrorMessageKey =
    | (typeof ERROR_KEYS_BY_CODE)[keyof typeof ERROR_KEYS_BY_CODE]
    | 'errors.unknown'

export type FailureMessageKey =
    (typeof FAILURE_KEYS_BY_CODE)[keyof typeof FAILURE_KEYS_BY_CODE]

// Maps, so that a code such as "toString" finds nothing.
export const ERROR_MESSAGE_KEYS = new Map<string, ErrorMessageKey>(
    Object.entries(ERROR_KEYS_BY_CODE),
)
export const FAILURE_MESSAGE_KEYS = new Map<string, FailureMessageKey>(
    Object.entries(FAILURE_KEYS_BY_CODE),
)
