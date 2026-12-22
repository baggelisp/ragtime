import { ACCEPTED_EXTENSIONS } from '@/constants/document.constant'

export class FileNameUtility {
    /** The name without the extension of a supported type. */
    static toTitle(name: string | null): string | null {
        if (!name) return null

        const extension = FileNameUtility.findExtension(name)
        if (!extension) return name

        return name.slice(0, -extension.length)
    }

    static toType(name: string | null): string | null {
        if (!name) return null

        const extension = FileNameUtility.findExtension(name)

        return extension?.slice(1).toUpperCase() ?? null
    }

    private static findExtension(name: string): string | null {
        const lowered = name.toLowerCase()
        const found = ACCEPTED_EXTENSIONS.find(
            (extension) => lowered.endsWith(extension) && lowered !== extension,
        )

        return found ?? null
    }
}
