import { useState, type ChangeEvent, type DragEvent } from 'react'

export const useFileDrop = (onFiles: (files: File[]) => void) => {
    const [isDragging, setIsDragging] = useState(false)

    const handleDragOver = (event: DragEvent) => {
        event.preventDefault()
        setIsDragging(true)
    }
    const handleDragLeave = () => setIsDragging(false)
    const handleDrop = (event: DragEvent) => {
        event.preventDefault()
        setIsDragging(false)
        const files = Array.from(event.dataTransfer.files)
        if (files.length > 0) onFiles(files)
    }
    const handleChange = (event: ChangeEvent<HTMLInputElement>) => {
        const files = Array.from(event.target.files ?? [])
        // Cleared, so that choosing the same file again is a change.
        event.target.value = ''
        if (files.length > 0) onFiles(files)
    }

    return {
        isDragging,
        handleDragOver,
        handleDragLeave,
        handleDrop,
        handleChange,
    }
}
