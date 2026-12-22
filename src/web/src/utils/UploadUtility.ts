import {
    ACCEPTED_EXTENSIONS,
    MAX_FILE_BYTES,
    MAX_FILES,
} from '@/constants/document.constant'
import { ERROR_CODES } from '@/constants/errorCode.constant'

export type UploadRejection = { fileName: string; code: string }
export type CheckUploadParams = { files: File[]; existingCount: number }
export type CheckUploadResult = {
    accepted: File[]
    rejected: UploadRejection[]
}

export class UploadUtility {
    static check({
        files,
        existingCount,
    }: CheckUploadParams): CheckUploadResult {
        const accepted: File[] = []
        const rejected: UploadRejection[] = []

        for (const file of files) {
            const isRoomLeft = existingCount + accepted.length < MAX_FILES
            const code = UploadUtility.decideFileProblem(file)
            const rejection =
                code ?? (isRoomLeft ? null : ERROR_CODES.tooManyFiles)

            if (rejection) {
                rejected.push({ fileName: file.name, code: rejection })
                continue
            }
            accepted.push(file)
        }

        return { accepted, rejected }
    }

    private static decideFileProblem(file: File): string | null {
        const name = file.name.toLowerCase()
        const isSupported = ACCEPTED_EXTENSIONS.some((extension) =>
            name.endsWith(extension),
        )

        if (!isSupported) return ERROR_CODES.fileTypeNotSupported
        if (file.size === 0) return ERROR_CODES.fileEmpty
        if (file.size > MAX_FILE_BYTES) return ERROR_CODES.fileTooLarge

        return null
    }
}
