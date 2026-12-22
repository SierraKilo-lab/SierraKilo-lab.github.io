#ifndef REDACTER_ALIASES_H
#define REDACTER_ALIASES_H
#include "redact.h"

#define PA_TOKEN_CAP 48
#define PA_MAX_OUTPUT (RD_MAX_TEXT * 4u)
typedef struct {
    wchar_t token[PA_TOKEN_CAP];
    wchar_t *value;
    RdKind kind;
    int allow_plain;
} PaAlias;
typedef struct { PaAlias entries[RD_MAX_MARKS]; size_t count; } PaMap;
typedef enum { PA_OK, PA_INVALID, PA_MEMORY, PA_LIMIT } PaError;

/* Initialize maps with {0}. Owned strings are process memory only. */
void pa_dispose(PaMap *map);
PaError pa_clone(PaMap *destination, const PaMap *source);
PaError pa_redact(const RdModel *model, const wchar_t *source, wchar_t **output, PaMap *map);
/* Exact numbered tokens; a plain tag is accepted only if it identifies one value.
   Unknown/ambiguous standard tags are preserved and counted, never guessed. */
PaError pa_restore(const PaMap *map, const wchar_t *reply, wchar_t **output, size_t *unresolved);
#endif
