#ifndef TEXTFILE_H
#define TEXTFILE_H
#include <windows.h>
/* UTF-8 (optional BOM) or UTF-16LE BOM. Reject embedded NULs/broken Unicode. */
BOOL text_load(const wchar_t *path, wchar_t **text, wchar_t *error, size_t capacity);
/* UTF-8 without BOM, written to a sibling temporary file then atomically renamed. */
BOOL text_save(const wchar_t *path, const wchar_t *text, wchar_t *error, size_t capacity);
#endif
