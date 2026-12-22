#ifndef REDACT_H
#define REDACT_H
#include <stddef.h>
#include <wchar.h>

#define RD_MAX_MARKS 256
#define RD_MAX_TEXT 1000000
typedef enum {
    RD_REDACTED, RD_CENSORED, RD_COMPANY, RD_NAME,
    RD_NOUN, RD_TEL, RD_EMAIL, RD_ADDRESS, RD_KIND_COUNT
} RdKind;
typedef enum { RD_OK, RD_EMPTY, RD_RANGE, RD_OVERLAP, RD_LIMIT, RD_MEMORY, RD_INVALID } RdError;
typedef struct { size_t start, end; RdKind kind; } RdMark;
typedef struct { RdMark marks[RD_MAX_MARKS]; size_t count; } RdModel;

const wchar_t *rd_tag(RdKind kind);
int rd_valid_utf16(const wchar_t *text, size_t length);
RdError rd_add(RdModel *model, const wchar_t *source, size_t start, size_t end, RdKind kind);
int rd_remove(RdModel *model, size_t index);
RdError rd_render(const RdModel *model, const wchar_t *source, wchar_t **output);
#endif
